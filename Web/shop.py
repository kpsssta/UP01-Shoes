"""Локальная демонстрация. Запуск из любой папки с Python 3.9+."""
from pathlib import Path
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json, mimetypes, sqlite3, secrets, hashlib, hmac, re, os, webbrowser
from decimal import Decimal
from math import ceil
from datetime import date
from contextlib import closing
from http.cookies import SimpleCookie

root = Path(__file__).resolve().parents[1]
database = Path(os.getenv("SHOES_SQLITE", root / 'Web' / 'shop.sqlite'))
sessions = {}

def connect():
    db = sqlite3.connect(database)
    db.row_factory = sqlite3.Row
    db.execute('PRAGMA foreign_keys=ON')
    return db

def init():
    with closing(connect()) as db, db:
        if db.execute("SELECT 1 FROM sqlite_master WHERE name='Products'").fetchone():
            return
        sql = (root/'db/schema.sql').read_text(encoding='utf-8-sig')
        sql = sql.split('BEGIN TRANSACTION;')[1].split('COMMIT;')[0]
        sql = sql.replace('int IDENTITY(1,1) PRIMARY KEY','INTEGER PRIMARY KEY AUTOINCREMENT')
        sql = sql.replace('nvarchar(max)','text').replace("N'", "'")
        db.execute('BEGIN')
        for q in sql.split(';\n'):
            if q.startswith('INSERT INTO') and q.split()[2] not in ('Items','Sizes'):
                q = q.replace('VALUES\n(', 'VALUES\n(NULL,').replace('),\n(', '),\n(NULL,')
            if q.strip():
                db.execute(q)
        db.execute("UPDATE Orders SET Placed=substr(Placed,1,4)||'-'||substr(Placed,5,2)||'-'||substr(Placed,7), Delivery=substr(Delivery,1,4)||'-'||substr(Delivery,5,2)||'-'||substr(Delivery,7)")

def purchase(category,supplier,count,price,discount):
    price, discount = Decimal(str(price)), Decimal(str(discount))
    if not price.is_finite() or not discount.is_finite() or price<=0 or count<1 or not 0<=discount<=100:
        return -1
    if category not in (1,2,3) or supplier not in (1,2):
        return -1
    weight=[0,115,140,205][category]
    result=ceil(price*(100-discount)*count*weight/[0,9970,9988][supplier])
    return result if result<=2147483647 else -1

def rows(db,sql,*params):
    return [dict(r) for r in db.execute(sql,params)]

def save(db,d):
    key=int(d.get('Id',0))
    order=d['kind']=='orders'
    table='Orders' if order else 'Products'
    if d.get('delete'):
        if not key:
            raise ValueError('Сначала выберите запись')
        if not order and db.execute('SELECT 1 FROM Items WHERE ProductId=?',(key,)).fetchone():
            raise ValueError('Товар входит в заказ. Удаление невозможно.')
        db.execute('DELETE FROM '+table+' WHERE Id=?',(key,))
        return
    if order:
        fields='UserId PointId StatusId Placed Delivery Code'.split()
        if date.fromisoformat(d['Delivery'])<date.fromisoformat(d['Placed']) or int(d['Code'])<1:
            raise ValueError('Проверьте даты и код выдачи')
        pairs=[(int(i),int(n)) for i,n in d['items']]
        if any(n<=0 for i,n in pairs):
            raise ValueError('Введите положительное количество')
        details, column='Items','OrderId'
    else:
        fields='Sku Name Unit Price SupplierId MakerId CategoryId Discount SizeRange Description Photo'.split()
        if not re.fullmatch(r'\d{1,10}(?:[.]\d{1,2})?',str(d['Price'])) or not 0<=int(d['Discount'])<=100:
            raise ValueError('Проверьте цену и скидку')
        pairs=[tuple(map(int,x.split(':'))) for x in d['sizes'].split(',')]
        if any(len(x)!=2 or not 1<=x[0]<=99 or x[1]<0 for x in pairs):
            raise ValueError('Пример записи остатков — 37:2, 38:4')
        if d['Photo'] and d['Photo'] not in photos:
            raise ValueError('Выберите изображение из каталога')
        details,column='Sizes','ProductId'
    if not pairs or len(set(k for k,n in pairs))!=len(pairs):
        raise ValueError('Заполните позиции без повторов')
    values=[str(d[k]).strip() for k in fields]
    if any(not v for k,v in zip(fields,values) if k!='Photo'):
        raise ValueError('Заполните все обязательные поля')
    if key:
        db.execute('UPDATE '+table+' SET '+','.join(k+'=?' for k in fields)+' WHERE Id=?',values+[key])
        db.execute('DELETE FROM '+details+' WHERE '+column+'=?',(key,))
    else:
        key=db.execute('INSERT INTO '+table+' ('+','.join(fields)+') VALUES ('+','.join('?'*len(fields))+')',values).lastrowid
    db.executemany('INSERT INTO '+details+' VALUES (?,?,?)',[(key,k,n) for k,n in pairs])

photos=sorted(f.name for f in (root/'images').iterdir() if f.stem.isdigit())
def authenticate(db,d):
    user={'name':'Гость','role':0}
    if not d.get('guest'):
        r=db.execute('SELECT * FROM Users WHERE Login=?',(d['login'].strip(),)).fetchone()
        if not r or not hmac.compare_digest(hashlib.pbkdf2_hmac('sha256',d['password'].encode(),bytes.fromhex(r['Salt']),100000).hex(),r['Digest']):
            raise ValueError('Неверный логин или пароль')
        user={'name':r['FullName'],'role':r['RoleId']}
    return user

def read_page(db,role,path):
    if path=='/products':
        products=rows(db,'''SELECT p.*, m.Name Maker,s.Name Supplier,c.Name Category
            FROM Products p JOIN Makers m ON p.MakerId=m.Id
            JOIN Suppliers s ON p.SupplierId=s.Id JOIN Categories c ON p.CategoryId=c.Id ORDER BY p.Id''')
        for p in products:
            sizes=rows(db,'SELECT * FROM Sizes WHERE ProductId=? ORDER BY ShoeSize',p['Id'])
            p['Stock']=sum(x['Stock'] for x in sizes)
            p['sizes']=', '.join('%s:%s'%(x['ShoeSize'],x['Stock']) for x in sizes)
        result={'list':products,'photos':photos}
        for t in ['Suppliers','Makers','Categories']:
            result[t]=rows(db,'SELECT Id,Name FROM '+t)
    elif path=='/orders' and role in (1,2):
        orders=rows(db,'''SELECT o.*, u.FullName, s.Name State, p.Name Address
            FROM Orders o JOIN Users u ON u.Id=o.UserId JOIN Statuses s ON s.Id=o.StatusId
            JOIN Points p ON p.Id=o.PointId ORDER BY o.Id''')
        for o in orders:
            lines=rows(db,'''SELECT p.*,i.Quantity FROM Items i
                JOIN Products p ON i.ProductId=p.Id WHERE OrderId=?''',o['Id'])
            o['items']=[[x['Id'],x['Quantity']] for x in lines]
            o['parts']=', '.join(x['Sku']+' × '+str(x['Quantity']) for x in lines)
            amounts=[purchase(x['CategoryId'],x['SupplierId'],x['Quantity'],x['Price'],x['Discount']) for x in lines]
            o['total']=sum(amounts) if -1 not in amounts else 'нет расчёта'
        result={'list':orders}
        if role==1:
            for t in ['Points','Statuses']:
                result[t]=rows(db,'SELECT Id,Name FROM '+t)
            result['Users']=rows(db,'SELECT Id,FullName AS Name FROM Users')
            result['Products']=rows(db,"SELECT Id,Sku||' — '||Name AS Name FROM Products")
    else:
        raise ValueError("Нет доступа")
    return result

class Handler(BaseHTTPRequestHandler):
    def respond(self,obj,code=200,kind='application/json',token=None):
        data=obj if isinstance(obj,bytes) else json.dumps(obj).encode()
        self.send_response(code)
        if token is not None:
            self.send_header('Set-Cookie','session='+token+'; HttpOnly; SameSite=Strict; Path=/')
        self.send_header('Content-Type',kind)
        self.send_header('Cache-Control','no-store')
        self.send_header('Content-Length',str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        if self.path=='/':
            return self.respond((root/'Web/index.html').read_bytes(),kind='text/html; charset=utf-8')
        if self.path.startswith('/images/') and self.path[8:] in photos+['picture.png','Icon.png']:
            return self.respond((root/self.path[1:]).read_bytes(),kind=mimetypes.guess_type(self.path)[0])
        self.respond({},404)

    def do_POST(self):
        if self.headers.get('Host')!=address or self.headers.get('Origin')!='http://'+address or self.headers.get('Content-Type')!='application/json':
            return self.respond({},403)
        try:
            d=json.loads(self.rfile.read(min(50000,int(self.headers['Content-Length']))))
            cookie=SimpleCookie(self.headers.get('Cookie','')).get('session')
            token=cookie.value if cookie else ''
            with closing(connect()) as db:
                if self.path=='/logout':
                    sessions.pop(token,None)
                    return self.respond({},token='')
                if self.path=='/login':
                    user=authenticate(db,d)
                    sessions.pop(token,None)
                    token=secrets.token_urlsafe(24)
                    sessions[token]=user
                    return self.respond(user,token=token)
                role=sessions.get(token,{}).get('role')
                if role is None or (self.path=='/orders' and role not in (1,2)) or (self.path=='/save' and role!=1):
                    return self.respond({'error':'Недостаточно прав'},403)
                if self.path=='/save':
                    with db:
                        save(db,d)
                    return self.respond({})
                result=read_page(db,role,self.path)
                self.respond(result)
        except (ValueError,TypeError,KeyError,OverflowError,sqlite3.Error) as e:
            self.respond({'error':str(e)},400)

if __name__=='__main__':
    init()
    address='127.0.0.1:8765'
    server=ThreadingHTTPServer(('127.0.0.1',8765),Handler)
    print('http://'+address,flush=True)
    if not os.getenv('SHOES_HEADLESS'):
        webbrowser.open('http://'+address)
    server.serve_forever()
