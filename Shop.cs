using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Globalization;
using Microsoft.Win32;

namespace Practice
{
    /// <summary>Навигация по каталогу, заказам и формам редактирования.</summary>
    internal partial class Shop
    {
        readonly Database db;
        readonly string[] config;
        readonly string images;
        readonly Window main;
        StackPanel list;
        TextBox search;
        ComboBox supplierFilter, sort;
        TextBlock counter;
        bool orders;
        string Title => config[1];
        Brush Color(string hex) => (Brush)new BrushConverter().ConvertFromString("#"+hex);
        Brush Ink => Color("202534");
        Brush OnAccent => Ink;

        [STAThread]
        static void Main(string[] args)
        {
            CultureInfo.CurrentCulture = new CultureInfo("ru-RU");
            var app = new Application();
            try
            {
                var root = AppDomain.CurrentDomain.BaseDirectory;
                if (args.Contains("--test"))
                {
                    RunChecks(root);
                    return;
                }
                var shop = new Shop(root);
                app.Run(shop.main);
            }
            catch(Exception e)
            {
                MessageBox.Show("Не удалось запустить магазин. Проверьте SQL Server LocalDB и файлы проекта.\n"+e.Message,"Ошибка запуска");
            }
        }
        public Shop(string root, bool testing=false)
        {
            config = File.ReadAllLines(Path.Combine(root,"shop.txt"));
            images = Path.Combine(root,"images");
            using (var stream = File.OpenRead(Path.Combine(root,"Styles.xaml")))
                Application.Current.Resources=(ResourceDictionary)XamlReader.Load(stream);
            db=new Database(root,testing ? "UP01ShoesCheck" : config[0]);
            main=WindowFor("Вход",510,495);
            LoginPage();
        }
        Window WindowFor(string name,double w,double h)
        {
            return new Window {Title=Title+" • "+name,Width=w,Height=h,MinWidth=Math.Min(490,w),
                MinHeight=Math.Min(430,h),FontFamily=new FontFamily(config[2]),FontSize=15,
                Background=Brushes.White,Foreground=Ink,WindowStartupLocation=WindowStartupLocation.CenterScreen,
                Icon=Photo("Icon.png").Source,UseLayoutRounding=true};
        }
        Image Photo(string file,double width=100,double height=88)
        {
            var path=Path.Combine(images,Path.GetFileName(file??""));
            if (!File.Exists(path)) path=Path.Combine(images,"picture.png");
            var bmp=new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption=BitmapCacheOption.OnLoad;
            bmp.UriSource=new Uri(path);
            bmp.DecodePixelWidth=320;
            bmp.EndInit();
            return new Image{Source=bmp,Width=width,Height=height,Stretch=Stretch.Uniform};
        }
        static T Add<T>(Panel parent,T child) where T:UIElement
        {
            parent.Children.Add(child);
            return child;
        }
        TextBlock Label(Panel p,string s,double size=15,bool bold=false,Brush ink=null)
        {
            return Add(p,new TextBlock{Text=s,FontSize=size,FontWeight=bold?FontWeights.Bold:FontWeights.Normal,
                TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,3,4,3),VerticalAlignment=VerticalAlignment.Center,Foreground=ink??Ink});
        }
        Button ButtonFor(Panel p,string text,Action action,bool primary=false)
        {
            var b=Add(p,new Button{Content=text});
            if(primary)
            {
                b.Background=Color(config[4]);
                b.Foreground=OnAccent;
            }
            b.Click+=(s,e)=>Guard(action);
            return b;
        }
        void Guard(Action action)
        {
            try { action(); }
            catch(Exception e)
            {
                MessageBox.Show(e.Message,"Проверьте данные",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        }
        StackPanel Row(Panel p) => Add(p,new StackPanel{Orientation=Orientation.Horizontal});
        TextBox Input(Panel p,string value="") => Add(p,new TextBox{Text=value});
        ComboBox Choice(Panel p,string table,int id=1,bool all=false)
        {
            var data=db.Read(table=="Users"?"SELECT Id, CONCAT(FullName,' • ',Login) Name FROM Users ORDER BY FullName":
                "SELECT Id,Name FROM "+table+" ORDER BY Name");
            if (all)
            {
                var r=data.NewRow();
                r.ItemArray=new object[]{0,"Все поставщики"};
                data.Rows.InsertAt(r,0);
            }
            return Add(p,new ComboBox{DisplayMemberPath="Name",SelectedValuePath="Id",ItemsSource=data.DefaultView,SelectedValue=id});
        }
        StackPanel Header(Panel p,string title,bool session)
        {
            var bar=Add(p,new DockPanel{Background=Color(config[3]),LastChildFill=true,Height=78});
            DockPanel.SetDock(bar,Dock.Top);
            Add(bar,new Border{Background=Brushes.White,CornerRadius=new CornerRadius(8),Margin=new Thickness(16,9,12,9),Child=Photo("Icon.png",60,56)});
            if(session)
            {
                var exit=ButtonFor(bar,"Выйти",LoginPage);
                exit.Margin=new Thickness(12,20,16,20);
                DockPanel.SetDock(exit,Dock.Right);
                var person=Add(bar,new StackPanel{VerticalAlignment=VerticalAlignment.Center});
                DockPanel.SetDock(person,Dock.Right);
                Label(person,db.Person,15,true,OnAccent);
                if(db.Role!="Гость") Label(person,db.Role,13,false,OnAccent);
            }
            var h=Add(bar,new StackPanel{VerticalAlignment=VerticalAlignment.Center});
            Label(h,title,23,true,OnAccent);
            return h;
        }
        void LoginPage()
        {
            db.Logout();
            main.Title=Title+" • Авторизация";
            main.Width=510;
            main.Height=495;
            var page=new DockPanel();
            main.Content=page;
            Header(page,Title,false);
            var form=Add(page,new StackPanel{Margin=new Thickness(40,20,40,12)});
            Label(form,"Вход в систему",23,true);
            Label(form,"Логин");
            var login=Input(form);
            Label(form,"Пароль");
            var password=Add(form,new PasswordBox());
            var feedback=Label(form,"",14,false,Brushes.Firebrick);
            ButtonFor(form,"Войти",()=>{
                if(db.Login(login.Text,password.Password)) Catalog();
                else feedback.Text="Неверный логин или пароль. Повторите ввод.";
            },true).IsDefault=true;
            ButtonFor(form,"Продолжить как гость",Catalog);
        }
        void Catalog()
        {
            orders=false;
            main.Width=1110;
            main.Height=740;
            main.Title=Title+" • Каталог";
            var page=new DockPanel();
            main.Content=page;
            Header(page,Title,true);
            var bar=Add(page,new DockPanel{Margin=new Thickness(14,12,14,6)});
            DockPanel.SetDock(bar,Dock.Top);
            if(db.Admin) DockPanel.SetDock(ButtonFor(bar,"+ Добавить товар",()=>Edit(false),true),Dock.Right);
            if(db.Staff) DockPanel.SetDock(ButtonFor(bar,"Заказы",OrderPage),Dock.Right);
            Label(bar,"Каталог товаров",22,true);
            counter=Label(bar,"",14);
            if(db.Staff)
            {
                var filters=Add(page,new DockPanel{Margin=new Thickness(14,0,14,8)});
                DockPanel.SetDock(filters,Dock.Top);
                sort=Add(filters,new ComboBox{Width=194,ItemsSource=new[]{"Сортировка","Остаток ↑","Остаток ↓","Цена ↑","Цена ↓","Скидка ↑","Скидка ↓"},SelectedIndex=0});
                DockPanel.SetDock(sort,Dock.Right);
                supplierFilter=Choice(filters,"Suppliers",0,true);
                supplierFilter.Width=220;
                DockPanel.SetDock(supplierFilter,Dock.Right);
                Label(filters,"Поиск",15,true);
                search=Input(filters);
                search.TextChanged+=(s,e)=>Guard(Refresh);
                supplierFilter.SelectionChanged+=(s,e)=>Guard(Refresh);
                sort.SelectionChanged+=(s,e)=>Guard(Refresh);
            }
            AttachList(page);
        }
        void OrderPage()
        {
            if(!db.Staff)return;
            orders=true;
            main.Title=Title+" • Заказы";
            var page=new DockPanel();
            main.Content=page;
            Header(page,Title,true);
            var bar=Add(page,new DockPanel{Margin=new Thickness(14,12,14,8)});
            DockPanel.SetDock(bar,Dock.Top);
            ButtonFor(bar,"← Каталог",Catalog);
            if(db.Admin) DockPanel.SetDock(ButtonFor(bar,"+ Добавить заказ",()=>Edit(true),true),Dock.Right);
            counter=Label(bar,"",21,true);
            AttachList(page);
        }
        void AttachList(Panel page)
        {
            list=new StackPanel{Margin=new Thickness(14,0,12,12)};
            Add(page,new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            Refresh();
        }
        void Refresh()
        {
            list.Children.Clear();
            var rows=orders?db.Orders():db.Staff?db.Products(search.Text,(int)(supplierFilter.SelectedValue??0),sort.SelectedIndex):db.Products();
            counter.Text=(orders?"Заказы  ·  ":"Найдено  ")+rows.Length;
            if(rows.Length==0) Label(list,"Нет совпадений. Измените условия поиска.");
            foreach(var r in rows) Card(r);
        }
        void Card(DataRow r)
        {
            var body=new DockPanel{Margin=new Thickness(12)};
            var card=Add(list,new Border{Child=body,CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1),
                BorderBrush=Color("CDD1D8"),Background=Brushes.White,Margin=new Thickness(2,4,2,5)});
            if(db.Admin)
            {
                card.Cursor=System.Windows.Input.Cursors.Hand;
                card.ToolTip="Открыть для редактирования";
                card.MouseLeftButtonUp+=(s,e)=>Guard(()=>Edit(orders,r));
            }
            var right=Add(body,new StackPanel{Width=165,VerticalAlignment=VerticalAlignment.Center});
            DockPanel.SetDock(right,Dock.Right);
            if(orders)
            {
                var info=Add(body,new StackPanel());
                Label(info,"Заказ № "+r["Id"]+"    /    "+r["Parts"],18,true);
                Label(info,r["FullName"]+"    •    Код выдачи "+r["Code"]);
                Label(info,"Пункт выдачи   "+r["Address"]);
                Label(info,"Оформлен   "+((DateTime)r["Placed"]).ToShortDateString());
                Label(info,"Закупка   "+r["Purchase"],16,true);
                Label(right,r["State"].ToString(),17,true);
                Label(right,"Выдача");
                Label(right,((DateTime)r["Delivery"]).ToShortDateString(),17,true);
                return;
            }
            var discount=(int)r["Discount"];
            var price=(decimal)r["Price"];
            var empty=(int)r["Stock"]==0;
            bool special=discount>int.Parse(config[6])&&!empty;
            card.Background=empty?Brushes.LightBlue:special?Color(config[5]):Brushes.White;
            var ink=special?Brushes.White:Ink;
            Add(body,new Border{Background=Brushes.White,CornerRadius=new CornerRadius(6),Child=Photo(r["Photo"].ToString(),130,116),Margin=new Thickness(0,0,12,0)});
            var details=Add(body,new StackPanel());
            Label(details,r["Category"]+"   /   "+r["Sku"],13,false,ink);
            Label(details,r["Name"].ToString(),17,true,ink);
            Label(details,r["Description"].ToString(),14,false,ink);
            Label(details,"Производитель  "+r["Maker"]+"     •     Поставщик  "+r["Supplier"],14,false,ink);
            Label(details,"Размеры и остатки   "+r["SizeList"],14,false,ink);
            Label(details,"На складе  "+r["Stock"]+" "+r["Unit"],15,true,ink);
            right.Background=Brushes.White;
            Label(right,"Скидка  "+discount+" %",15,true);
            if(discount>0) Label(right,price.ToString("N2")+" ₽",15,false,Brushes.Red).TextDecorations=TextDecorations.Strikethrough;
            Label(right,ShoeRules.Rules.FinalPrice(price,discount).ToString("N2")+" ₽",20,true,Brushes.Black);
        }
    }
}
