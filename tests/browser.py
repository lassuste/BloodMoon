"""Run against an empty BloodMoon-II.exe --test server using Python Playwright."""
import os
from playwright.sync_api import sync_playwright

url = os.getenv('BLOODMOON_URL', 'http://127.0.0.1:9734')
blocked = """for(const key of ['localStorage','sessionStorage'])
 Object.defineProperty(window,key,{get(){throw new DOMException('blocked','SecurityError')}})"""
quota = """Storage.prototype.setItem=function(){throw new DOMException('full','QuotaExceededError')}"""
broken = """if(!localStorage.getItem('bloodmoon.keys'))localStorage.setItem('bloodmoon.keys','{')"""

def run(browser, script):
    page = browser.new_page()
    page.set_default_timeout(12000)
    errors = []
    page.on('pageerror', lambda e: errors.append(str(e)))
    page.add_init_script(script)
    page.goto(url)
    page.wait_for_function('connected && state?.phase===0 && !$("join").disabled')
    assert page.locator('.hero').count() == 6
    page.locator('.hero').nth(2).click()
    page.click('#controls')
    mouse = page.context.new_cdp_session(page)
    for digit, button, mask in [('3','back',8), ('1','forward',16)]:
        page.locator('#bindings').get_by_text(digit,exact=True).click()
        for kind,bits in [('mousePressed',mask),('mouseReleased',0)]:
            mouse.send('Input.dispatchMouseEvent', dict(type=kind,x=100,y=100,button=button,buttons=bits,clickCount=1))
    assert page.evaluate('[bindings.first[0],bindings.item1[0]]') == ['Mouse4','Mouse5']
    if script == broken:
        page.reload()
        page.wait_for_function('connected && !!state')
        assert page.evaluate('hero===2 && bindings.first[0]==="Mouse4"')
        page.click('#controls')
    page.click('#defaults')
    assert page.evaluate('bindings.first[0]==="Digit3"')
    page.click('#done')
    page.click('#join')
    page.wait_for_function('me?.[2]===2')
    page.click('#quick')
    page.wait_for_function('state.phase===2')
    identity = page.evaluate('me[0]')
    page.evaluate('ws.close()')
    page.wait_for_function('!connected')
    page.wait_for_function('connected && me && state.phase===2 && !resuming')
    assert page.evaluate('me[0]') == identity
    page.evaluate("send('leave')")
    page.wait_for_function('state.phase===0 && !me')
    assert not errors, errors
    page.close()

with sync_playwright() as pw:
    with pw.chromium.launch(executable_path=os.getenv('CHROMIUM')) as browser:
        for name,script in [('blocked',blocked),('quota',quota),('broken',broken)]:
            run(browser,script)
            print(name,'passed')
