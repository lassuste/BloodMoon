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

def check_match(browser):
    desktop = browser.new_page(viewport=dict(width=1280,height=800))
    phone = browser.new_page(viewport=dict(width=360,height=740),is_mobile=True,has_touch=True)
    errors = []
    for page in [desktop,phone]:
        page.set_default_timeout(15000)
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.goto(url)
        page.wait_for_function('connected && state?.phase===0')
        page.click('#join')
        page.wait_for_function('!!me')
    desktop.wait_for_function('state.p.length===2')
    desktop.select_option('#mode', '0')
    desktop.wait_for_function('state.settings.mode===0')
    desktop.click('#moreRules summary')
    crypt = desktop.locator('[data-rule="crypt"]')
    desktop.select_option('#huntTime','300')
    desktop.wait_for_function('state.duration===300')
    assert crypt.is_checked() and crypt.is_enabled()
    desktop.select_option('#huntTime','60')
    desktop.wait_for_function('state.duration===60')
    assert crypt.is_disabled() and not crypt.is_checked()
    desktop.click('#moreRules summary')
    desktop.click('#quick')
    desktop.wait_for_function('state.phase===2')
    phone.wait_for_function('state.phase===2')
    assert phone.evaluate('state.classic.crypt===0 && state.classic.seals.length===2')
    assert phone.evaluate('state.classic.site') == desktop.evaluate('state.classic.site')
    assert phone.evaluate('state.tiles[state.classic.site]==="U"')
    first_round, identity = phone.evaluate('[state.round,me[0]]')
    phone.tap('#toolsMenu')
    assert phone.evaluate("""[...document.querySelectorAll('nav .icon')].every(
        el=>el.offsetWidth>=44 && el.offsetHeight>=44)""")
    phone.tap('#toolsMenu')
    desktop.evaluate("""()=>{send('dash',{x:1,y:0});send('ability')}""")
    desktop.wait_for_function("state.replies?.some(r=>r[2]==='dashing')")
    phone.reload()
    phone.wait_for_function('!!me && state.phase===2')
    assert phone.evaluate('me[0]') == identity
    desktop.wait_for_function('state.phase===5', timeout=30000)
    assert desktop.locator('.personalRecap').is_visible()
    assert desktop.evaluate('state.places.length===2 && state.schema===3')
    desktop.get_by_text('Реванш',exact=True).click()
    phone.wait_for_function('state.phase===2')
    assert phone.evaluate('[state.round,me[0]]') == [first_round+1,identity]
    phone.evaluate("send('leave')")
    desktop.wait_for_function('state.phase===5')
    desktop.evaluate("send('leave')")
    assert not errors, errors
    desktop.close()
    phone.close()

with sync_playwright() as pw:
    with pw.chromium.launch(executable_path=os.getenv('CHROMIUM')) as browser:
        for name,script in [('blocked',blocked),('quota',quota),('broken',broken)]:
            run(browser,script)
            print(name,'passed')
        check_match(browser)
        print('mobile menu, actions, reload, results and rematch passed')
