from drv import *
s = Site({'/': ('text/html; charset=utf-8', '<title>첫 페이지</title><h1 id=h>안녕</h1><a href="/b">b</a><script>window.x=1</script>'), '/b': ('text/html', '<title>B</title>b')})
b = Browser('first'); print('start s', round(b.up, 2)); print(b.cmd('status'))
print(b.go(s.a + '/'), b.cur()); print('eval', b.ev('document.title+x'), 'iso', b.cmd('t.mine', js='typeof __hn+typeof window.x').get('r'), 'page sees', b.ev('typeof hnSend+typeof __hn'))
print(b.shot('first.png')); print(b.cmd('status')); print('exit', b.quit())
