from PyQt5.QtWidgets import (QApplication,QWidget,QLabel,QLineEdit,QComboBox,
    QPushButton,QVBoxLayout,QHBoxLayout,QGridLayout,QScrollArea,QDialog,
    QMessageBox,QFrame,QFormLayout)
from PyQt5.QtCore import Qt
from PyQt5.QtGui import QPixmap
from shop import init,connect,photos,root,save,read_page,authenticate
from datetime import date
import sys
from html import escape

def label(text,size=16,bold=False):
    w=QLabel(str(text))
    w.setTextFormat(Qt.PlainText)
    w.setStyleSheet('font-size:%dpx;font-weight:%s;background:transparent;'%(size,'bold' if bold else 'normal'))
    return w

def btn(text,fn,primary=False):
    w=QPushButton(text)
    w.clicked.connect(lambda checked=False:fn())
    if primary:w.setStyleSheet('background:#00fa9a;border-color:#00c97b')
    return w

def row(parent):
    r=QHBoxLayout()
    parent.addLayout(r)
    return r

def image(name,width,height):
    f=root/'images'/(name or 'picture.png')
    pix=QPixmap(str(f if f.is_file() else root/'images/picture.png'))
    w=QLabel()
    w.setAlignment(Qt.AlignCenter)
    w.setFixedSize(width,height)
    w.setStyleSheet('background:white;border-radius:6px;')
    w.setPixmap(pix.scaled(width,height,Qt.KeepAspectRatio,Qt.SmoothTransformation))
    return w

def combo(items,key=None):
    w=QComboBox()
    w.setMinimumWidth(90)
    w.setSizeAdjustPolicy(QComboBox.AdjustToMinimumContentsLengthWithIcon)
    for r in items:w.addItem(r['Name'],r['Id'])
    if w.findData(key)>=0:w.setCurrentIndex(w.findData(key))
    return w

class Window(QWidget):
    def __init__(self):
        super().__init__()
        self.db=connect()
        self.resize(1060,730)
        self.layoutMain=QVBoxLayout(self)
        self.layoutMain.setContentsMargins(0,0,0,0)
        self.layoutMain.setSpacing(0)
        self.login()

    def screen(self,title):
        self.setWindowTitle('Магазин обуви • '+title)
        while self.layoutMain.count():
            self.layoutMain.takeAt(0).widget().deleteLater()
        bar=QFrame()
        bar.setStyleSheet('QFrame {background:#7fff00;} QPushButton{background:white}')
        self.layoutMain.addWidget(bar)
        h=QHBoxLayout(bar)
        h.setContentsMargins(22,10,22,10)
        h.addWidget(image('Icon.png',72,58))
        h.addSpacing(8)
        h.addWidget(label('Магазин обуви',26,True),1)
        if self.user:
            info=QVBoxLayout()
            h.addLayout(info)
            info.addWidget(label(self.user['name'],18,True))
            info.addWidget(label(['Гость','Администратор','Менеджер','Клиент'][self.role]))
            h.addSpacing(8)
            h.addWidget(btn('Выйти',self.login))
        main=QWidget()
        self.layoutMain.addWidget(main,1)
        self.box=QVBoxLayout(main)
        self.box.setContentsMargins(20,16,20,16)
        self.box.setSpacing(12)

    def login(self):
        self.user=None
        self.screen('Вход')
        pane=QFrame()
        pane.setObjectName('pane')
        pane.setFixedWidth(420)
        form=QVBoxLayout(pane)
        form.setContentsMargins(36,30,36,32)
        form.setSpacing(12)
        form.addWidget(label('Вход в систему',25,True))
        self.username=QLineEdit()
        self.password=QLineEdit()
        self.password.setEchoMode(QLineEdit.Password)
        for title,w in [('Логин',self.username),('Пароль',self.password)]:
            form.addWidget(label(title,17))
            form.addWidget(w)
        self.feedback=label('')
        self.feedback.setStyleSheet('color:firebrick')
        form.addWidget(self.feedback)
        form.addWidget(btn('Войти',self.enter,True))
        form.addWidget(btn('Продолжить как гость',lambda:self.enter(True)))
        self.password.returnPressed.connect(self.enter)
        self.box.addWidget(pane,0,Qt.AlignCenter)

    def enter(self,guest=False):
        try:
            self.user=authenticate(self.db,dict(login=self.username.text(),
                password=self.password.text(),guest=guest))
            self.role=self.user['role']
            self.page()
        except ValueError as e:self.feedback.setText(str(e))

    def page(self,orders=False):
        self.orders=orders
        self.path='/orders' if orders else '/products'
        self.data=read_page(self.db,self.role,self.path)
        title='Заказы' if orders else 'Каталог обуви'
        self.screen(title)
        h=row(self.box)
        h.addWidget(label(title,24,True))
        self.count=label('')
        h.addWidget(self.count,1)
        if self.role in (1,2):
            h.addWidget(btn('Назад в каталог' if orders else 'Заказы',lambda:self.page(not orders)))
            if self.role==1:h.addWidget(btn('Добавить '+('заказ' if orders else 'товар'),lambda:self.edit({}),True))
            if not orders:
                filters=row(self.box)
                self.search=QLineEdit()
                self.search.setPlaceholderText('Поиск по наименованию, артикулу или описанию')
                filters.addWidget(self.search,2)
                self.supplier=combo([dict(Id=0,Name='Все поставщики')]+self.data['Suppliers'])
                self.sort=QComboBox()
                self.sort.addItems(['Сортировка','Остаток ↑','Остаток ↓'])
                for w in [self.supplier,self.sort]:
                    filters.addWidget(w,1)
                    w.currentIndexChanged.connect(self.refresh)
                self.search.textChanged.connect(self.refresh)
        self.scroll=QScrollArea()
        self.scroll.setWidgetResizable(True)
        self.scroll.setFrameShape(QFrame.NoFrame)
        self.box.addWidget(self.scroll,1)
        self.refresh()

    def refresh(self):
        records=self.data['list'][:]
        if not self.orders and self.role in (1,2):
            sup=self.supplier.currentData()
            words=self.search.text().lower().split()
            records=[r for r in records if (not sup or r['SupplierId']==sup)
                and all(x in ' '.join(map(str,r.values())).lower() for x in words)]
            if self.sort.currentIndex():
                records.sort(key=lambda r:r['Stock'],reverse=self.sort.currentIndex()==2)
        self.records=records
        self.count.setText('  •  '+str(len(records)))
        view=QWidget()
        cards=QVBoxLayout(view)
        cards.setContentsMargins(0,0,7,0)
        cards.setSpacing(10)
        for r in records:
            card=QFrame()
            card.setObjectName('card')
            color='white'
            line=QHBoxLayout(card)
            line.setContentsMargins(15,12,16,12)
            line.setSpacing(16)
            if self.orders:
                title='Заказ № %s    /    %s'%(r['Id'],r['parts'])
                details=[r['FullName']+'     •     Код выдачи '+str(r['Code']),r['Address'],
                    'Оформлен '+date.fromisoformat(r['Placed']).strftime('%d.%m.%Y')+'     •     Закупка '+str(r['total'])]
                right=[r['State'],'Дата выдачи',date.fromisoformat(r['Delivery']).strftime('%d.%m.%Y')]
            else:
                line.addWidget(image(r['Photo'],132,114))
                if not r['Stock']:color='#add8e6'
                elif r['Discount']>15:color='#2e8b57'
                title=r['Name']+'    /    '+r['Sku']
                details=[r['Category']+'    ·    '+r['Description'],
                    'Производитель '+r['Maker']+'     •     Поставщик '+r['Supplier'],
                    'На складе %d %s     •     Размеры и остатки  %s'%(r['Stock'],r['Unit'],r['sizes'])]
                right=['Скидка %s %%'%r['Discount'],'%.2f ₽'%r['Price'] if r['Discount'] else '',
                    '%.2f ₽'%(r['Price']*(100-r['Discount'])/100)]
            card.setStyleSheet('QFrame#card{background:'+color+';border:1px solid #cdd7d2;border-radius:8px}')
            col=QVBoxLayout()
            line.addLayout(col,1)
            for i,text in enumerate([title]+details):
                w=label(text,20 if not i else 16,i in (0,3))
                w.setWordWrap(True)
                if color=='#2e8b57':w.setStyleSheet(w.styleSheet()+'color:white;')
                col.addWidget(w)
            price=QFrame()
            price.setStyleSheet('background:white;border-radius:6px')
            price.setFixedWidth(162)
            side=QVBoxLayout(price)
            for i,text in enumerate(right):
                w=label(text,19 if i==2 else 16,i!=1)
                if not self.orders and i==1:
                    font=w.font()
                    font.setStrikeOut(True)
                    w.setFont(font)
                    w.setStyleSheet('color:red')
                w.setAlignment(Qt.AlignCenter)
                side.addWidget(w)
            line.addWidget(price)
            if self.role==1:
                card.setCursor(Qt.PointingHandCursor)
                card.mouseReleaseEvent=lambda event,item=r:self.edit(item)
            cards.addWidget(card)
        if not records:cards.addWidget(label('Совпадений нет'))
        cards.addStretch()
        self.scroll.setWidget(view)

    def edit(self,r):
        if self.role!=1:return
        self.dialog=w=QDialog(self)
        w.setModal(True)
        w.setFixedWidth(786)
        w.setWindowTitle('Магазин обуви')
        b=QVBoxLayout(w)
        b.setContentsMargins(24,18,24,20)
        b.setSpacing(12)
        b.addWidget(label(('Редактирование' if r else 'Добавление')+
            (' заказа' if self.orders else ' товара')+(' № '+str(r['Id']) if r else ''),23,True))
        grid=QGridLayout()
        grid.setHorizontalSpacing(16)
        b.addLayout(grid)
        fields={}
        def field(k,t,default='',items=None):
            val=r.get(k,default)
            node=combo(items,val) if items else QLineEdit(str(val))
            i=len(fields)
            grid.addWidget(label(t,16,True),2*(i//2),i%2)
            grid.addWidget(node,2*(i//2)+1,i%2)
            fields[k]=node
            return node
        pairs=[]
        if self.orders:
            field('UserId','Покупатель',7,self.data['Users'])
            field('PointId','Пункт выдачи',1,self.data['Points'])
            field('StatusId','Статус',1,self.data['Statuses'])
            field('Code','Код получения')
            field('Placed','Дата заказа',str(date.today()))
            field('Delivery','Дата выдачи',str(date.today()))
            b.addWidget(label('Артикул и количество пар',18,True))
            lines=QVBoxLayout()
            b.addLayout(lines)
            def line(key=1,n=1):
                container=QWidget()
                h=QHBoxLayout(container)
                h.setContentsMargins(0,0,0,0)
                c=combo(self.data['Products'],key)
                qty=QLineEdit(str(n))
                h.addWidget(c,4)
                h.addWidget(qty,1)
                pair=(c,qty)
                pairs.append(pair)
                def remove():
                    pairs.remove(pair)
                    container.deleteLater()
                h.addWidget(btn('Убрать',remove))
                lines.addWidget(container)
                w.adjustSize()
            for item in r.get('items',[[1,1]]):line(*item)
            b.addWidget(btn('Ещё товар',line))
        else:
            field('Sku','Артикул')
            field('Name','Наименование')
            field('CategoryId','Категория',1,self.data['Categories'])
            field('MakerId','Производитель',1,self.data['Makers'])
            field('SupplierId','Поставщик',1,self.data['Suppliers'])
            field('Unit','Единица измерения','шт.')
            field('Price','Цена, ₽','0')
            field('Discount','Скидка, %','0')
            field('SizeRange','Размерный ряд','36-41')
            field('sizes','Размер и остаток','37:0')
            field('Description','Описание')
            photo=field('Photo','Фотография','',[dict(Name='Без фотографии',Id='')]+[dict(Name=f,Id=f) for f in photos])
            prev=image(r.get('Photo'),142,88)
            b.addWidget(prev)
            photo.currentIndexChanged.connect(lambda:prev.setPixmap(image(photo.currentData(),142,88).pixmap()))
        def apply(delete=False):
            if delete and QMessageBox.question(w,'Удаление','Удалить запись?')!=QMessageBox.Yes:return
            d={k:v.currentData() if isinstance(v,QComboBox) else v.text() for k,v in fields.items()}
            d.update(kind=self.path[1:],Id=r.get('Id',0),delete=delete,
                items=[[v.currentData(),n.text()] for v,n in pairs])
            try:
                with self.db:save(self.db,d)
                w.accept()
                self.data=read_page(self.db,self.role,self.path)
                self.refresh()
            except Exception as e:QMessageBox.warning(w,'Проверьте данные',str(e))
        foot=row(b)
        if r:foot.addWidget(btn('Удалить',lambda:apply(True)))
        foot.addStretch()
        foot.addWidget(btn('Отмена',w.reject))
        foot.addWidget(btn('Сохранить',apply,True))
        w.show()

def launch():
    init()
    app=QApplication(sys.argv)
    app.setStyle('Fusion')
    app.setStyleSheet("""
    QWidget {font-family:"Times New Roman","Liberation Serif";font-size:17px;color:#152720;background:#f4f6f5}
    QFrame#pane,QDialog {background:white;border:1px solid #d5deda;border-radius:10px}
    QPushButton,QLineEdit,QComboBox {padding:8px 12px;border:1px solid #b8c5c0;background:white;border-radius:5px}
    QPushButton {font-weight:bold;background:#edf1ef}
    QPushButton:hover {border-color:#00ad69}
    QComboBox::drop-down {width:18px;border:0}
    """)
    window=Window()
    window.show()
    return app,window
if __name__=='__main__':
    app,w=launch()
    sys.exit(app.exec_())
