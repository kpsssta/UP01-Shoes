using System;
using System.IO;
using System.Linq;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Diagnostics;
namespace Practice
{
    internal partial class Shop
    {
        static void Snap(Window w,string file)
        {
            var content=(FrameworkElement)w.Content;
            var size=new Size(w.Width-16,w.Height-40);
            content.Measure(size);
            content.Arrange(new Rect(size));
            content.UpdateLayout();
            var bmp=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
            var visual=new DrawingVisual();
            using(var g=visual.RenderOpen())g.DrawRectangle(Brushes.White,null,new Rect(size));
            bmp.Render(visual);
            bmp.Render(content);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using(var f=File.Create(file)) png.Save(f);
        }
        public static void RunChecks(string root)
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("ru-RU");
            var folder=Path.Combine(root,"docs");
            Directory.CreateDirectory(folder);
            var log=Path.Combine(folder,"Checks.txt");
            File.WriteAllText(log,DateTime.Now.ToString()+"\n");
            void Check(bool success,string note)
            {
                if(!success)throw new Exception(note);
                Debug.WriteLine(note);
                File.AppendAllText(log,"OK  "+note+"\n");
            }
            try
            {
                var app=new Shop(root,true);
                var db=app.db;
                void Shot(int n,Window w=null)=>Snap(w??app.main,Path.Combine(folder,n+".png"));
                Shot(1);
                int total=db.Products().Length;
                Check(total==30,"Гость. Карточек в каталоге "+total);
                app.Catalog();
                Shot(2);
                bool denied=false;
                try {db.Orders();} catch(UnauthorizedAccessException){denied=true;}
                Check(denied&&!db.Staff,"Гость. Просмотр заказов закрыт");
                Check(!db.Login("invalid","invalid"),"Отказ при неверном пароле");
                var accounts=File.ReadAllLines(Path.Combine(root,"demo.txt"));
                void Enter(int i)
                {
                    var pair=accounts[i].Split('|');
                    Check(db.Login(pair[0],pair[1])&&db.Person==pair[2]&&db.Role==pair[3],db.Role+" • "+db.Person);
                    app.Catalog();
                }
                Enter(2);
                Shot(8);
                Check(!db.Staff&&db.Products("нетсовпадений").Length==total,"Клиент. Полный каталог без фильтра");
                app.LoginPage();
                Check(db.Person=="Гость","Клиент. Сеанс завершён");
                Enter(1);
                var first=db.Products()[0];
                app.supplierFilter.SelectedValue=first["SupplierId"];
                app.sort.SelectedIndex=2;
                app.search.Text=first["Name"].ToString().Split(' ')[0];
                Shot(7);
                Check(db.Staff&&!db.Admin&&app.list.Children.Count>0&&db.Products("zzz000нет").Length==0,"Менеджер. Совместный поиск, фильтр и сортировка");
                for(int i=1;i<=6;i++)
                {
                    var values=db.Products("",0,i).Select(x=>Convert.ToDecimal(x[new[]{"Stock","Price","Discount"}[(i-1)/2]])).ToArray();
                    Check(values.SequenceEqual(i%2==1?values.OrderBy(x=>x):values.OrderByDescending(x=>x)),"Сортировка "+i);
                }
                app.OrderPage();
                Shot(9);
                denied=false;
                try {db.Delete(false,-1);} catch(UnauthorizedAccessException){denied=true;}
                Check(db.Orders().Length==10&&denied,"Менеджер. 10 заказов, запись запрещена");
                Enter(0);
                app.sort.SelectedIndex=1;
                Shot(3);
                Shot(4,app.Editor(false));
                Shot(10,app.Editor(false,first));
                app.OrderPage();
                Shot(5);
                Check(WSUniversalLib.Calculation.GetQuantityForOrder(3,1,15,200,10)==5552,
                    "Расчёт объёма закупки");
                Check(db.Orders().All(r=>r["Purchase"].ToString()!="нет расчёта"),
                    "Закупка по всем заказам");
                Shot(6,app.Editor(true));
                Shot(11,app.Editor(true,db.Orders()[0]));
                Check(db.Admin && (int)db.Read("SELECT COUNT(*) FROM Items").Rows[0][0]==20,"20 позиций заказов");
                Check((int)db.Read("SELECT SUM(Stock) FROM Sizes").Rows[0][0]==252,"Остатки по размерам");
                int id=db.SaveProduct(0,ShoeRules.Rules.ParseSizes("37:7"),"UP"+Guid.NewGuid().ToString("N"),"Тест","шт.",25.50m,1,1,1,15,"36-41","Проверка",null);
                var sku="T"+Guid.NewGuid().ToString("N");
                db.SaveProduct(id,ShoeRules.Rules.ParseSizes("37:0"),sku,"Тест 2","шт.",30m,1,1,1,18,"36-41","Проверка",null);
                Check(db.Products(sku).Length==1,"Администратор. Создание и изменение товара");
                var lines=new Dictionary<int,int>{{id,2}};
                int order=db.SaveOrder(0,7,1,DateTime.Today,DateTime.Today.AddDays(1),951,1,lines);
                denied=false;
                try {db.Delete(false,id);} catch(InvalidOperationException){denied=true;}
                Check(denied,"Запрет удаления связанного товара");
                db.SaveOrder(order,7,2,DateTime.Today,DateTime.Today.AddDays(2),952,2,lines);
                Check(db.Orders().Any(r=>(int)r["Id"]==order&&(int)r["Code"]==952),"Администратор. Создание и изменение заказа");
                db.Delete(true,order);
                db.Delete(false,id);
                Check(db.Products().Length==total&&db.Orders().Length==10,"Тестовые записи удалены");
                Check(ShoeRules.Rules.FinalPrice(599m,20)==479.20m,"Цена со скидкой");
                var result=Path.Combine(folder,"Screens.docx");
                File.Copy(Path.Combine(root,"Screens.template.docx"),result,true);
                using(var stream=File.Open(result,FileMode.Open,FileAccess.ReadWrite))
                using(var zip=new System.IO.Compression.ZipArchive(stream,System.IO.Compression.ZipArchiveMode.Update))
                {
                    for(int i=1;i<=11;i++)
                    {
                        var path="word/media/image"+i+".png";
                        zip.GetEntry(path).Delete();
                        using(var output=zip.CreateEntry(path).Open())
                        using(var input=File.OpenRead(Path.Combine(folder,i+".png")))
                            input.CopyTo(output);
                    }
                }
                Check(true,"DONE");
            }
            catch(Exception e){File.AppendAllText(log,e.ToString()); Environment.ExitCode=1;}
        }
    }
}
