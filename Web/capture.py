from desktop import *
from PyQt5.QtTest import QTest
app,w=launch()
users=[x.split('|') for x in (root/'demo.txt').read_text(encoding='utf-8-sig').splitlines()]
def shot(i,widget=w):
    QTest.qWait(70)
    assert widget.grab().save(str(root/'docs/screens'/('%02d.png'%i)))
def auth(i):
    w.login()
    w.username.setText(users[i][0])
    w.password.setText(users[i][1])
    w.enter()
    assert w.role==i+1
shot(2)
w.enter(True)
assert len(w.records)==30
shot(3)
auth(2)
shot(4)
auth(1)
w.search.setText('ботинки Kari')
w.supplier.setCurrentIndex(1)
w.sort.setCurrentIndex(2)
print('Filter',len(w.records),[x['Stock'] for x in w.records])
shot(5)
w.page(True)
shot(9)
auth(0)
w.sort.setCurrentIndex(1)
shot(6)
for n in [7,8,11,12]:
    if n==11:
        w.page(True)
        shot(10)
        print([r['total'] for r in w.records])
    w.edit({} if n in (7,11) else w.data['list'][0])
    shot(n,w.dialog)
    w.dialog.reject()
