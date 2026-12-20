"""One touch client plus 3 or 7 socket peers. Run against an empty --test server."""
import os
from playwright.sync_api import sync_playwright

url = os.getenv('BLOODMOON_URL', 'http://127.0.0.1:9734')

def match(browser, count):
    page = browser.new_page(viewport=dict(width=360,height=740),is_mobile=True,has_touch=True)
    page.set_default_timeout(32000)
    errors = []
    page.on('pageerror', lambda e: errors.append(str(e)))
    page.goto(url)
    wait = page.wait_for_function
    wait('state?.phase===0&&state.p.length===0')
    page.tap('#join')
    wait('!!me')
    page.evaluate("""n=>{
      window.guests=Array.from({length:n-1},(_,i)=>{
        const socket=new WebSocket('ws://'+location.host+'/play'),g={socket};
        socket.onopen=()=>socket.send(JSON.stringify({op:'join',name:'Guest'+i,hero:i%6}));
        socket.onmessage=e=>{
          const s=JSON.parse(e.data);
          if(s.tiles)g.tiles=s.tiles;
          if(s.phase===2)g.layout=JSON.stringify(s.classic);
          g.round=s.round;g.phase=s.phase;g.places=s.places?.length
        };
        setInterval(()=>{if(socket.readyState===1)socket.send('{"op":"ping"}')},2000);
        return g
      })
    }""",count)
    wait(f'state.p.length==={count}')
    page.tap('#quick')
    wait('state.phase===2 && guests.every(g=>g.phase===2&&g.round===state.round)')
    assert page.evaluate('guests.every(g=>g.tiles===state.tiles&&g.layout===JSON.stringify(state.classic))')
    first = page.evaluate('state.round')
    wait('state.phase===5&&guests.every(g=>g.places===state.p.length)')
    assert page.evaluate('state.places.length')==count
    page.get_by_text('Реванш',exact=True).tap()
    wait('state.phase===2 && guests.every(g=>g.phase===2&&g.round===state.round)')
    assert page.evaluate('state.round')==first+1
    assert page.evaluate('state.p.every(p=>!p[46].trial&&!p[46].path&&!p[46].weapon&&!p[46].trade)')
    page.evaluate("""()=>{guests.forEach(g=>g.socket.send('{"op":"leave"}'));send('leave')}""")
    wait('state.phase===0')
    assert not errors, errors
    page.close()
    print(count,'clients passed')

with sync_playwright() as pw:
    with pw.chromium.launch(executable_path=os.getenv('CHROMIUM')) as browser:
        for n in (4,8):
            match(browser,n)
