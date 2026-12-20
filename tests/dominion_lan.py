"""Run against an empty --test server. Python 3.11+ with websockets 16."""
import asyncio
import json
import os
import time
from websockets.asyncio.client import connect

url = os.getenv('BLOODMOON_URL', 'http://127.0.0.1:9734')

async def send(ws, op, **args):
    await ws.send(json.dumps(dict(op=op, **args)))

async def receive(ws, predicate):
    while True:
        packet = json.loads(await asyncio.wait_for(ws.recv(), 6))
        if predicate(packet):
            return packet

async def play(ws, survivor):
    lives = set()
    sent = -1
    last = 0
    while True:
        s = await receive(ws, lambda s: s.get('realm') and s.get('self'))
        h = s['self']
        if s['phase'] == 5:
            assert s['result'] == 'survival'
            assert (s['winner'] == h['id']) == survivor
            if not survivor:
                assert lives == {0, 1, 2, 3} and h['outOfPlay'], lives
            return s
        assert not s['towers']
        assert all(u['room'] == h['room'] or (h['room'] < 0 and u['room'] == 0 and u['sprite'] >= 6) for u in s['units'])
        assert len(s['bases']) == int(h['room'] < 0 and h['hp'] > 0)
        if time.monotonic() - last > 1:
            await send(ws, 'ping')
            last = time.monotonic()
        if survivor or not h['hp']:
            continue
        lives.add(h['hearts'])
        # Use manual mode without a cursor, allowing the monsters to kill the player.
        if h['room'] < 0:
            x = h['x']
            await send(ws, 'walk', x=-1 if x > -198 else 1 if x < -315 else 0,
                       rule=1, round=s['round'])
            if -345 < x < -180 and sent != h['revision']:
                await send(ws, 'moon', name='door', version=h['revision'], round=s['round'])
                sent = h['revision']
        else:
            assert h['room'] == h['id']
            if h['y'] > 40:
                await send(ws, 'walk', y=-1, rule=1, round=s['round'])

async def match(count):
    sockets = []
    try:
        for i in range(count):
            ws = await connect(url.replace('http:', 'ws:') + '/play', origin=url, ping_interval=None)
            sockets.append(ws)
            await send(ws, 'join', name='Test'+str(i), hero=i % 6)
            await receive(ws, lambda s: s.get('me') and s['phase'] == 0)
        host = sockets[0]
        await send(host, 'option', name='mode', choice=7)
        await send(host, 'start')
        result = await asyncio.gather(*(play(ws, i == 0) for i, ws in enumerate(sockets)))
        assert all(len(s['scores']) == count for s in result)
        await send(host, 'rematch', round=result[0]['round'])
        for ws in sockets:
            s = await receive(ws, lambda s: s['round'] > result[0]['round'])
            h = s['self']
            assert h['hearts'] == 3 and h['level'] == 1 and not h['curse'] and h['room'] < 0
            assert not h['held'] and not h['coins'] and not s['loot'] and not s['towers']
            assert all(i['slot'] < 6 and i['place'] == -1 for i in h['bag'])
        print(count, 'clients, elimination and rematch passed', result[0]['t']/1000, 'game seconds')
    finally:
        for ws in reversed(sockets):
            await send(ws, 'leave')
            await ws.close()

async def main():
    for count in (2, 4, 8):
        await asyncio.wait_for(match(count), 300)

asyncio.run(main())
