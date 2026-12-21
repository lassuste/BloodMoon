"""Exercise desktop movement and input on an empty --test server."""
import os
from playwright.sync_api import sync_playwright

url = os.getenv('BLOODMOON_URL', 'http://127.0.0.1:9734')
with sync_playwright() as pw:
    with pw.chromium.launch(executable_path=os.getenv('CHROMIUM')) as browser:
        p = browser.new_page(viewport=dict(width=1366, height=768))
        errors = []
        p.on('pageerror', lambda e: errors.append(str(e)))
        p.set_default_timeout(12000)
        p.goto(url)
        p.click('#join')
        p.locator('#domStart:visible, #start:visible').first.click()
        wait = p.wait_for_function
        wait('state?.realm && me?.hp > 0')
        p.click('#controls')
        mouse = p.context.new_cdp_session(p)
        def side(btn, mask):
            for kind, bits in [('mousePressed', mask), ('mouseReleased', 0)]:
                mouse.send('Input.dispatchMouseEvent', dict(type=kind, x=100, y=100, button=btn,
                                                           buttons=bits, clickCount=1))
        for key, btn, mask in [('I', 'back', 8), ('V', 'forward', 16)]:
            p.locator('#bindings').get_by_text(key, exact=True).click()
            side(btn, mask)
        p.click('#done')
        assert p.evaluate('[bindings.bag[0], bindings.aim[0]]') == ['Mouse4', 'Mouse5']
        side('forward', 16)
        wait('me.manual')
        for action, panel in [('Tab', 'tree'), ('m', 'map'), (None, 'bag')]:
            if action:
                p.keyboard.press(action)
            else:
                side('back', 8)
            wait("pane === '" + panel + "' && !me.manual")
            x = p.evaluate('me.x')
            p.keyboard.down('a')
            wait('me.x < '+str(x-18))
            p.keyboard.up('a')
        assert p.locator('.heroStats div').count() == 6
        same, foreign = p.evaluate("""() => {
            const item={...moonEquip(2),place:0};
            return [moonInfo(item),moonInfo({...item,hero:(me.hero+1)%6,level:4})]
        }""")
        assert 'neutral' in same and '→' in same and 'Если надеть' in same
        assert 'Другой класс' in foreign and 'neutral' in foreign and 'positive' not in foreign
        p.hover('[data-slot="0"]')
        wait("!moonTip.hidden && moonTip.innerText.includes('Надето') && moonTip.innerText.includes('Урон')")
        p.drag_and_drop('[data-slot="0"]', '[data-cell="2"]')
        wait('moonEquip(0) == null && me.bag.some(i=>i.place===2)')
        p.click('[data-op="filter"][data-id="2"]')
        assert p.locator('.gridBag button').count() == 0
        p.click('[data-op="filter"][data-id="1"]')
        p.click('[data-op="sort"]')
        wait('me.bag.some(i=>i.slot===0 && i.place===0)')
        p.hover('.gridBag button')
        wait("!moonTip.hidden && moonTip.innerText.includes('Если надеть')")
        p.click('.gridBag button')
        p.click('[data-op="store"]')
        wait('!me.bag.some(i=>i.slot===0)')
        assert not p.locator('#vault .stored').count()
        if p.evaluate('me.x < -15'):
            p.keyboard.down('d')
            wait('me.x > -12')
            p.keyboard.up('d')
        p.keyboard.down('s')
        wait('me.y > 110 && moonNearby()?.[0] === \'vault\'')
        p.keyboard.up('s')
        p.keyboard.press('e')
        wait("me.vault && pane==='bag'")
        assert p.locator('[data-vault-cell]').count() == p.locator('[data-cell]').count() == 48
        for width, height in [(1280,720),(1366,768),(1440,900),(1920,1080)]:
            p.set_viewport_size(dict(width=width,height=height))
            top, bottom = [p.locator(css).bounding_box() for css in ['.packGrid','.stored']]
            assert all(top[k] == bottom[k] for k in ('x','width','height')), (top,bottom)
            assert bottom['y'] > top['y'] + top['height']
            assert p.evaluate('moonPanel.scrollHeight <= moonPanel.clientHeight')
        p.set_viewport_size(dict(width=1366,height=768))
        p.drag_and_drop('#vault .stored button','[data-cell="0"]')
        wait('me.bag.some(i=>i.slot===0 && i.place===0)')
        p.drag_and_drop('.packGrid button','[data-vault-cell="14"]')
        wait('me.bag.some(i=>i.place===-2 && i.vaultCell===14)')
        # Move down one row, releasing on the bottom half of the same 1x2 item.
        box = p.locator('.stored button').bounding_box()
        x, y = box['x'] + box['width']/2, box['y'] + box['height']/4
        p.mouse.move(x, y)
        p.mouse.down()
        p.mouse.move(x, y + box['height']/2, steps=8)
        wait("document.querySelectorAll('.dropCell').length===2")
        p.mouse.up()
        wait('me.bag.some(i=>i.place===-2 && i.vaultCell===22)')
        p.drag_and_drop('.stored button','[data-vault-cell="35"]')
        wait('me.bag.some(i=>i.place===-2 && i.vaultCell===35)')
        p.keyboard.press('Escape')
        wait('!pane && !me.vault')
        p.keyboard.press('e')
        wait("me.vault && me.bag.some(i=>i.place===-2 && i.vaultCell===35)")
        p.drag_and_drop('#vault .stored button','[data-cell="1"]')
        wait('me.bag.some(i=>i.slot===0 && i.place===1)')
        p.keyboard.down('w')
        wait('me.y < 21 && !me.vault')
        p.keyboard.up('w')
        p.click('.gridBag button')
        p.click('[data-op="equip"]')
        wait('!!moonEquip(0)')
        p.keyboard.press('Tab')
        wait("pane === 'tree'")
        for branch in range(3):
            p.click(f'[data-op="branch"][data-id="{branch}"]')
            assert p.locator('[data-node]').count() == 20
            p.hover('[data-node="20"]')
            wait("!moonTip.hidden && moonTip.innerText.includes('19')")
        p.keyboard.press('Escape')
        wait('me.manual && !pane')
        for key, direction in [('d',1),('s',0),('w',2),('a',3)]:
            p.keyboard.down(key)
            wait(f'state.units.some(u=>u.id===me.id && u.facing==={direction} && u.moving)')
            p.keyboard.up(key)
            wait(f'state.units.some(u=>u.id===me.id && u.facing==={direction} && !u.moving)')
        p.keyboard.down('a')
        wait('me.x < -207')
        p.keyboard.up('a')
        p.keyboard.press('e')
        wait('me.room>0')
        wait('me.explored && voiceBuffer?.duration > 17')
        start = p.evaluate('me.explored')
        def opacity(x,y):
            return p.evaluate("""([x,y])=>farmFog().getContext('2d')
                .getImageData((x+state.farm[0])/5+8,(y+state.farm[1])/5+8,1,1).data[3]""",[x,y])
        assert opacity(0,785)==0 and opacity(0,-700)==255
        p.keyboard.press('m')
        wait("pane === 'map' && !!document.querySelector('#moonMap')")
        p.keyboard.down('w')
        wait('me.y < 315')
        p.keyboard.up('w')
        assert p.evaluate('me.explored') != start
        assert p.evaluate('moonAt([0,785])>state.sight')
        assert opacity(0,785)==0 and opacity(0,-700)==255
        p.keyboard.press('m')
        p.mouse.move(350, 205)
        p.keyboard.press('q')
        wait('me.cast > 0 && me.aimed')
        p.keyboard.press('Space')
        wait('me.dash > 0')
        identity = p.evaluate('me.id')
        p.reload()
        wait('state?.realm && me?.room>0 && me.manual')
        assert p.evaluate('me.id') == identity
        assert opacity(0,785)==0
        p.evaluate("send('back')")
        wait("state.phase===0 && !$('quick').hidden")
        p.click('#leave')
        wait("!me")
        assert not errors, errors
        print('Moon Hunt desktop controls, panels, gear and session passed')
