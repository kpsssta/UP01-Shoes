from tempfile import TemporaryDirectory
import os,sqlite3
from pathlib import Path
from math import nan,inf
tmp=TemporaryDirectory()
os.environ["SHOES_SQLITE"]=str(Path(tmp.name)/'test.sqlite')
from shop import init,connect,read_page,authenticate,purchase,save,root
init()
db=connect()
accounts=(root/'demo.txt').read_text(encoding='utf-8-sig').splitlines()
for role,record in enumerate(accounts,1):
    login,password,*_=record.split('|')
    assert authenticate(db,dict(login=login,password=password))['role']==role
assert authenticate(db,{'guest':True})['role']==0
try:
    authenticate(db,dict(login=login,password='bad'))
    raise AssertionError('Password')
except ValueError:pass
for role in (0,3):
    try:
        read_page(db,role,'/orders')
        raise AssertionError('Orders')
    except ValueError:pass
print('OK: 4 roles, wrong password, guest/client denial')
def products():return read_page(db,1,'/products')['list']
def orders():return read_page(db,2,'/orders')['list']
assert len(products())==30 and len(orders())==10
assert sum(r['Stock'] for r in products())==252
assert len([r for r in products() if not r['Stock']])==2
assert sum(len(o['items']) for o in orders())==20
assert orders()[0]['total']==18488
print('OK: 30 products, 252 pairs, 10 orders, 20 lines')
def write(**d):
    with db:save(db,d)
p=products()[0].copy()
p.update(Id=0,Sku='TEST-01',kind='products',sizes='37:1, 38:3')
write(**p)
p['Id']=products()[-1]['Id']
p['sizes']='37:6'
write(**p)
assert products()[-1]['Stock']==6
o=orders()[0].copy()
o.update(kind='orders',Id=0,items=[[p['Id'],2]])
write(**o)
o['Id']=orders()[-1]['Id']
o['Code']=976
write(**o)
assert orders()[-1]['Code']==976
try:
    write(kind='products',Id=p['Id'],delete=True)
    raise AssertionError('Linked deletion')
except ValueError:pass
try:
    write(**dict(o,Code=955,items=[[999999,2]]))
    raise AssertionError('Missing FK')
except sqlite3.IntegrityError:pass
assert orders()[-1]['Code']==976 and orders()[-1]['items']==o['items']
write(kind='orders',Id=o['Id'],delete=True)
write(kind='products',Id=p['Id'],delete=True)
assert len(products())==30 and len(orders())==10
assert not db.execute('pragma foreign_key_check').fetchall()
print('OK: insert, update, rollback, protected delete, cleanup')
cases=[
 (3,1,15,200,10,5552),(1,1,2,4990,3,11167),(1,2,2,3244,2,7321),
 (1,1,1,100,0,116),(2,1,1,100,0,141),(2,2,1,100,0,141),
 (3,2,1,100,0,206),(2,1,1,997,0,1400),(2,2,1,2497,0,3500),
 (1,1,2,10.5,12.5,22),(1,1,1,500,100,0),(0,1,1,10,0,-1),
 (4,1,1,10,0,-1),(1,0,1,10,0,-1),(1,3,1,10,0,-1),(1,1,0,10,0,-1),
 (1,1,-2,10,0,-1),(1,1,1,0,0,-1),(1,1,1,-1,0,-1),
 (1,1,1,10,-1,-1),(1,1,1,10,101,-1),(1,1,1,nan,0,-1),
 (1,1,1,10,nan,-1),(1,1,1,inf,0,-1),(3,2,2147483647,200,10,-1)]
for *args,expected in cases:
    assert purchase(*args)==expected,args
print('OK: 25 reference calculations (Python)')
db.close()
tmp.cleanup()
