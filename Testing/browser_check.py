"""Run against an isolated workspace with Chrome and Playwright."""
import os, subprocess, time, tempfile, urllib.request
from pathlib import Path
from playwright.sync_api import sync_playwright
root=Path(__file__).resolve().parents[1]
web=root/'Source/WebsiteOfflineDownloader.Web'
url='http://127.0.0.1:15085'
out=root/'Testing'
with tempfile.TemporaryDirectory() as tmp:
    env=dict(os.environ, Hosting__Urls=url,Storage__RootPath=tmp+'/sites',
             Storage__LimitsPath=tmp+'/limits.json',ConnectionStrings__DefaultConnection='Data Source='+tmp+'/test.db')
    server=subprocess.Popen(['dotnet','bin/Debug/net8.0/WebsiteOfflineDownloader.Web.dll'],cwd=web,env=env,stdout=subprocess.DEVNULL,creationflags=subprocess.CREATE_NO_WINDOW)
    try:
        for _ in range(40):
            time.sleep(.25)
            if server.poll() is not None: raise RuntimeError('Server stopped')
            try:
                if urllib.request.urlopen(url).status==200:break
            except OSError:pass
        with sync_playwright() as pw:
            browser=pw.chromium.launch(channel='chrome',headless=True)
            page=browser.new_page(viewport={'width':1400,'height':850})
            page.set_default_timeout(10000)
            page.on('dialog',lambda dialog:dialog.accept())
            page.on('console',lambda msg:print('log',msg.text[:200]) if msg.type=='error' and 'Blocked script execution' not in msg.text else None)
            page.on('response',lambda res:print(res.status,res.url) if '/preview/' in res.url else None)
            page.on('pageerror',lambda exc:print('Page error',exc))
            page.goto(url+'/Home/Settings')
            for k,v in [('Pages',3),('Assets',8),('Seconds',10)]:
                page.fill('#'+k,str(v))
            page.click('button')
            page.wait_for_selector('.alert')
            assert page.input_value('#Pages')=='3'
            page.goto(url+'/Home/Download')
            page.fill('input[name=url]','http://127.0.0.1/')
            page.click('button')
            page.wait_for_selector('.validation-summary-errors')
            print('settings, private IP rejection OK')
            def submit(site):
                page.goto(url+'/Home/Download')
                page.fill('input[name=url]',site)
                page.click('button')
                page.wait_for_url('**/Progress/*')
            submit('https://example.org/')
            page.wait_for_url('**/Details/*',timeout=60000)
            print(page.locator('main').inner_text())
            page.wait_for_timeout(800)
            assert page.frames[-1].title()=='Example Domain'
            assert len(page.frames)>1 and len(page.frames[-1].locator('body').inner_text())>10
            page.screenshot(path=out/'Preview.png')
            page.goto(url+'/Home/Library')
            page.fill('[name=q]','no-site.invalid')
            page.click('button')
            page.wait_for_selector('.empty')
            page.goto(url+'/Home/Library')
            page.click('td a')
            page.click('form.delete button')
            page.wait_for_selector('.empty')
            print('preview, search and deletion OK')
            submit('https://books.toscrape.com/')
            page.click('form button')
            page.wait_for_url('**/Details/*',timeout=30000)
            assert page.locator('.tag').get_attribute('title')=='Cancelled'
            print('cancel OK')
            submit('https://books.toscrape.com/')
            page.wait_for_url('**/Details/*',timeout=150000)
            print(page.locator('main').inner_text())
            frame=page.frame_locator('iframe')
            links=frame.locator('a[href*=".html"]')
            print('local links',links.count())
            assert links.count()>0
            if links.count():
                page.route('**/*',lambda route:route.continue_() if route.request.url.startswith(url+'/') else route.abort())
                dest=links.first.get_attribute('href')
                links.first.click()
                page.frames[1].wait_for_url('**/'+dest)
                page.wait_for_load_state('networkidle')
                assert page.frames[1].locator('body').inner_text()
                print('local navigation OK')
            page.goto(url)
            page.screenshot(path=out/'Dashboard.png')
            page.set_viewport_size({'width':390,'height':844})
            assert page.evaluate('document.documentElement.scrollWidth <= innerWidth')
            browser.close()
    finally:
        server.terminate()
        server.wait()
