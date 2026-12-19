using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Practice
{
    internal partial class Shop
    {
        void Edit(bool order,DataRow row=null)
        {
            if(!db.Admin)return;
            var w=Editor(order,row);
            w.Owner=main;
            if(w.ShowDialog()==true)
            {
                Refresh();
                MessageBox.Show("Список обновлён.","Изменения сохранены",MessageBoxButton.OK,MessageBoxImage.Information);
            }
        }
        Window Editor(bool order,DataRow row=null)
        {
            var title=(row==null?"Добавление ":"Редактирование ")+(order?"заказа":"товара");
            var w=WindowFor(title,order?710:840,order?680:730);
            var page=new DockPanel();
            w.Content=page;
            Header(page,title+(row==null?"":"   № "+row["Id"]),false);
            var buttons=Add(page,new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(10)});
            DockPanel.SetDock(buttons,Dock.Bottom);
            var fields=new StackPanel{Margin=new Thickness(20,10,20,10)};
            Add(page,new ScrollViewer{Content=fields,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            var save=order?OrderForm(fields,row):ProductForm(fields,row);
            if(row!=null) ButtonFor(buttons,"Удалить",()=>{
                if(MessageBox.Show("Удалить запись № "+row["Id"]+"?","Подтвердите удаление",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
                db.Delete(order,(int)row["Id"]);
                if(!order) RemovePhoto(row["Photo"].ToString());
                w.DialogResult=true;
            }).Foreground=Brushes.Firebrick;
            ButtonFor(buttons,"Отмена",()=>w.DialogResult=false).IsCancel=true;
            ButtonFor(buttons,"Сохранить",()=>{
                save();
                w.DialogResult=true;
            },true);
            return w;
        }
        static int Number(TextBox field,int max=int.MaxValue)
        {
            int value;
            if(!int.TryParse(field.Text,out value)||value<0||value>max)throw new Exception("Введите целое число от 0 до "+max+".");
            return value;
        }
        void RemovePhoto(string file)
        {
            if(file==""||file=="picture.png"||file.StartsWith("icon."))return;
            if(db.Read("SELECT Id FROM Products WHERE Photo=@p0",file).Rows.Count==0)
                File.Delete(Path.Combine(images,Path.GetFileName(file)));
        }
        Action ProductForm(StackPanel form,DataRow row)
        {
            string Value(string key,string def="")=>row==null?def:row[key].ToString();
            int Id(string key)=>row==null?1:(int)row[key];
            var top=Add(form,new DockPanel());
            var photo=Add(top,new StackPanel{Width=195,Margin=new Thickness(0,0,15,0)});
            string previous=Value("Photo");
            var preview=Add(photo,Photo(previous,180,118));
            BitmapSource selected=null;
            ButtonFor(photo,"Выбрать фото",()=>{
                var picker=new OpenFileDialog{Filter="Изображения|*.png;*.jpg;*.jpeg;*.bmp"};
                if(picker.ShowDialog()!=true)return;
                var source=new BitmapImage();
                source.BeginInit();
                source.CacheOption=BitmapCacheOption.OnLoad;
                source.UriSource=new Uri(picker.FileName);
                source.EndInit();
                var factor=Math.Min(1,Math.Min(300.0/source.PixelWidth,200.0/source.PixelHeight));
                selected=new TransformedBitmap(source,new ScaleTransform(factor,factor));
                preview.Source=selected;
            });
            var first=Add(top,new StackPanel());
            Label(first,"Артикул");
            var sku=Input(first,Value("Sku"));
            Label(first,"Наименование");
            var name=Input(first,Value("Name"));
            var pair=Row(form);
            var left=Add(pair,new StackPanel{Width=375});
            var right=Add(pair,new StackPanel{Width=375});
            Label(left,"Категория");
            var category=Choice(left,"Categories",Id("CategoryId"));
            Label(right,"Производитель");
            var brand=Choice(right,"Makers",Id("MakerId"));
            Label(left,"Поставщик");
            var supplier=Choice(left,"Suppliers",Id("SupplierId"));
            Label(right,"Единица измерения");
            var unit=Input(right,Value("Unit","шт."));
            Label(left,"Цена, ₽");
            var price=Input(left,Value("Price","0"));
            Label(right,"Размер и остаток, например 37:2, 38:4");
            var stock=Input(right,Value("SizeList","37:0"));
            Label(left,"Скидка, %");
            var discount=Input(left,Value("Discount","0"));
            Label(right,"Фото сохраняется в папке images.\nМаксимальный размер 300 × 200 пикселей.",14);
            Label(form,"Размерный ряд");
            var range=Input(form,Value("SizeRange","36-41"));
            Label(form,"Описание");
            var description=Input(form,Value("Description"));
            description.Height=70;
            description.AcceptsReturn=true;
            description.TextWrapping=TextWrapping.Wrap;
            description.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
            return ()=>{
                decimal amount;
                if(!decimal.TryParse(price.Text.Replace('.',','),out amount)||amount<0||Math.Round(amount,2)!=amount)
                    throw new Exception("Укажите неотрицательную цену с точностью до копеек.");
                if(new[]{sku,name,unit,description,range}.Any(t=>string.IsNullOrWhiteSpace(t.Text)))throw new Exception("Заполните артикул, название, единицу измерения и описание.");
                var sizes=ShoeRules.Rules.ParseSizes(stock.Text);
                var pct=Number(discount,100);
                string file=previous;
                if(selected!=null)
                {
                    file=Guid.NewGuid()+".png";
                    var encoder=new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(selected));
                    using(var output=File.Create(Path.Combine(images,file))) encoder.Save(output);
                }
                try
                {
                    db.SaveProduct(row==null?0:Id("Id"),sizes,sku.Text.Trim(),name.Text.Trim(),unit.Text.Trim(),amount,
                        supplier.SelectedValue,brand.SelectedValue,category.SelectedValue,pct,range.Text.Trim(),description.Text.Trim(),file==""?null:file);
                }
                catch
                {
                    if(file!=previous) File.Delete(Path.Combine(images,file));
                    throw;
                }
                if(file!=previous) RemovePhoto(previous);
            };
        }
        Action OrderForm(StackPanel form,DataRow row)
        {
            int Id(string key,int def=1)=>row==null?def:(int)row[key];
            Label(form,"Покупатель");
            var client=Choice(form,"Users",Id("UserId",7));
            Label(form,"Адрес пункта выдачи");
            var point=Choice(form,"Points",Id("PointId"));
            var pair=Row(form);
            var left=Add(pair,new StackPanel{Width=315});
            var right=Add(pair,new StackPanel{Width=315});
            Label(left,"Статус заказа");
            var status=Choice(left,"Statuses",Id("StatusId"));
            Label(right,"Код выдачи");
            var code=Input(right,row==null?"":row["Code"].ToString());
            Label(left,"Дата заказа");
            var placed=Add(left,new DatePicker{SelectedDate=row==null?DateTime.Today:(DateTime)row["Placed"],Margin=new Thickness(4)});
            Label(right,"Дата выдачи");
            var delivery=Add(right,new DatePicker{SelectedDate=row==null?DateTime.Today.AddDays(3):(DateTime)row["Delivery"],Margin=new Thickness(4)});
            Label(form,"Состав заказа",18,true);
            Label(form,"Артикул и наименование товара                                                   Количество",14);
            var lines=Add(form,new StackPanel());
            var values=new List<Func<KeyValuePair<int,int>>>();
            var products=db.Read("SELECT Id, CONCAT(Sku,' — ',Name) Caption FROM Products ORDER BY Id");
            void Line(int id,int qty)
            {
                var line=Row(lines);
                var item=Add(line,new ComboBox{Width=426,DisplayMemberPath="Caption",SelectedValuePath="Id",ItemsSource=products.DefaultView,SelectedValue=id,IsTextSearchEnabled=true});
                var count=Input(line,qty.ToString());
                count.Width=78;
                Func<KeyValuePair<int,int>> read=()=>new KeyValuePair<int,int>((int)(item.SelectedValue??0),Number(count));
                values.Add(read);
                ButtonFor(line,"Убрать",()=>{
                    values.Remove(read);
                    lines.Children.Remove(line);
                });
            }
            if(row==null) Line(0,1);
            else foreach(DataRow r in db.Read("SELECT * FROM Items WHERE OrderId=@p0",row["Id"]).Rows) Line((int)r["ProductId"],(int)r["Quantity"]);
            ButtonFor(form,"+ Ещё товар",()=>Line(0,1));
            return ()=>{
                var items=new Dictionary<int,int>();
                foreach(var read in values)
                {
                    var item=read();
                    if(item.Key==0||item.Value==0||items.ContainsKey(item.Key)) throw new Exception("Выберите разные товары и укажите положительное количество.");
                    items.Add(item.Key,item.Value);
                }
                if(!placed.SelectedDate.HasValue||!delivery.SelectedDate.HasValue)throw new Exception("Укажите обе даты.");
                db.SaveOrder(Id("Id",0),(int)client.SelectedValue,(int)point.SelectedValue,placed.SelectedDate.Value,delivery.SelectedDate.Value,Number(code),(int)status.SelectedValue,items);
            };
        }
    }
}
