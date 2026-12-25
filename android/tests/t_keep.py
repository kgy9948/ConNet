"""잃지 않기: 쓰던 글이 있는 탭을 닫기 전에 묻기, 대답을 기다리는 동안과 멈춘 뒤의 주소, 뒤에서 여는 탭, 사이트 글자 크기"""
from drv import *
import threading, http.server, sys
class S(http.server.BaseHTTPRequestHandler):
    hits = []
    def do_GET(s):
        S.hits.append(s.path)
        if s.path.startswith('/never'): time.sleep(40); return
        b = {'/w': '<title>W</title><textarea id=t style="width:90%;height:120px"></textarea>', '/q': '<title>Q</title><input id=t name=q style="width:90%;height:60px">'}.get(s.path, '<title>P</title><p id=p>page</p>'); s.send_response(200); s.send_header('Content-Type', 'text/html; charset=utf-8'); s.end_headers(); s.wfile.write(('<!doctype html><meta name=viewport content="width=device-width">' + b).encode())
    def log_message(*a): pass
v = http.server.ThreadingHTTPServer(('127.0.0.1', 8768), S); threading.Thread(target=v.serve_forever, daemon=True).start(); U = 'http://10.0.2.2:8768'
cur = lambda: (lambda s: s['tabs'][s['cur']])(st()); n = lambda: len(st()['tabs']); last = lambda: str(st()['cur'])
asked = lambda: wait(lambda: 'Yes' in st()['asks'], 20)
def shut(): door('shut', last()); time.sleep(.5)
def typ(u):
    door('open', U + u); wait(lambda: cur()['u'].endswith(u) and cur()['p'] == 100, 40); wait(lambda: js('!!document.getElementById("t")'), 20)
    for _ in range(4):
        tapjs('document.getElementById("t")'); time.sleep(1.5); sh('input text hello')
        if wait(lambda: js('document.getElementById("t").value'), 8): break
fresh(boot=False); door('load', U + '/p'); loaded('/p', 60)
typ('/w'); ok(wait(lambda: cur()['dirty'], 15), '쓰던 글을 앎', cur()); m = n(); shut(); ok(asked() and n() == m, '닫기 전에 물음', st()['asks']); time.sleep(1.5); shot('keep_ask'); r = door('yes', '0'); time.sleep(1); ok('닫을까요' in r and n() == m and 'hello' in js('t.value'), '취소하면 그대로', r); shut(); asked(); door('yes', '1'); ok(wait(lambda: n() == m - 1, 15), '닫기를 고르면 닫힘', n())
typ('/q'); time.sleep(2); ok(not cur()['dirty'], '찾기 칸은 치지 않음'); m = n(); shut(); ok(wait(lambda: n() == m - 1, 15) and not st()['asks'].count('Yes'), '묻지 않고 닫힘')
typ('/w'); wait(lambda: cur()['dirty'], 15); js('t.value="";1'); tapjs('document.body'); ok(wait(lambda: not cur()['dirty'], 15), '보내서 비워지면 풀림'); shut()
door('load', U + '/never'); ok(wait(lambda: '/never' in S.hits, 25) and wait(lambda: cur()['a'].endswith('/never'), 10), '기다리는 동안 가려는 주소', cur()); time.sleep(1); shot('keep_wait'); door('stop'); time.sleep(1.5); ok(cur()['a'].endswith('/never'), '멈춰도 남음', cur()); k = S.hits.count('/never'); door('act', 'reload'); ok(wait(lambda: S.hits.count('/never') == k + 1, 20), '새로 고침은 그 주소로', S.hits); door('stop'); time.sleep(1); door('load', U + '/p'); ok(wait(lambda: cur()['a'].endswith('/p') and cur()['p'] == 100, 40), '열리면 진짜 주소', cur()['a'])
print(N[0], 'checks', len(BAD), 'bad'); sys.exit(len(BAD))
