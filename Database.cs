using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace Practice
{
    /// <summary>Параметризованные запросы и атомарное сохранение состава заказа.</summary>
    internal sealed class Database
    {
        public readonly string Name;
        public readonly string Root;
        public string Role { get; private set; } = "Гость";
        public string Person { get; private set; } = "Гость";
        public bool Admin => Role == "Администратор";
        public bool Staff => Admin || Role == "Менеджер";
        public readonly string Server;
        public Database(string root, string name)
        {
            var source = Environment.GetEnvironmentVariable("SHOES_SERVER");
            var connection = new SqlConnectionStringBuilder
            {
                DataSource = string.IsNullOrWhiteSpace(source)
                    ? @"(localdb)\MSSQLLocalDB" : source,
                IntegratedSecurity = true,
                ConnectTimeout = 120
            };
            Server = connection.ConnectionString + ";Initial Catalog=";
            Name = name;
            Root = root;
            if (!Regex.IsMatch(name, "^UP01[A-Za-z0-9]+$")) throw new Exception("Проверьте имя БД.");
            using (var cn = new SqlConnection(Server+"master"))
            {
                cn.Open();
                if (new SqlCommand("SELECT OBJECT_ID(N'"+name+".dbo.Products')",cn).ExecuteScalar()==DBNull.Value)
                {
                    var script = File.ReadAllText(Path.Combine(root,"db","schema.sql"));
                    script = script.Replace("UP01Shoes",Name);
                    foreach (var batch in Regex.Split(script,@"(?im)^\s*GO\s*$"))
                        if (batch.Trim()!="") new SqlCommand(batch,cn){CommandTimeout=300}.ExecuteNonQuery();
                }
            }
        }
        private SqlCommand Command(SqlConnection cn,SqlTransaction tx,string sql,object[] args)
        {
            var cmd = new SqlCommand(sql,cn,tx);
            for (int i=0;i<args.Length;i++)
                cmd.Parameters.AddWithValue("@p"+i,args[i]??DBNull.Value);
            return cmd;
        }
        public DataTable Read(string sql,params object[] args)
        {
            using (var cn = new SqlConnection(Server+Name))
            using (var cmd = Command(cn,null,sql,args))
            {
                cn.Open();
                var table = new DataTable();
                using (var reader = cmd.ExecuteReader()) table.Load(reader);
                return table;
            }
        }
        public void Logout()
        {
            Person = Role = "Гость";
        }
        public bool Login(string login,string password)
        {
            Logout();
            var users = Read("SELECT u.*, r.Name RoleName FROM Users u JOIN Roles r ON r.Id=u.RoleId WHERE Login=@p0",login.Trim());
            if (users.Rows.Count!=1) return false;
            var user = users.Rows[0];
            string salt = user["Salt"].ToString();
            byte[] bytes = Enumerable.Range(0,16).Select(i=>Convert.ToByte(salt.Substring(2*i,2),16)).ToArray();
            using (var key = new Rfc2898DeriveBytes(password,bytes,100000,HashAlgorithmName.SHA256))
            {
                var hash = BitConverter.ToString(key.GetBytes(32)).Replace("-","").ToLowerInvariant();
                if (hash!=user["Digest"].ToString()) return false;
            }
            Person = user["FullName"].ToString();
            Role = user["RoleName"].ToString();
            return true;
        }
        public DataRow[] Products(string search="",int supplier=0,int sort=0)
        {
            var rows = Read(@"SELECT p.*,m.Name Maker,s.Name Supplier,c.Name Category,
                (SELECT SUM(Stock) FROM Sizes WHERE ProductId=p.Id) Stock,
                (SELECT STRING_AGG(CONCAT(ShoeSize, ':', Stock), ', ') WITHIN GROUP (ORDER BY ShoeSize)
                 FROM Sizes WHERE ProductId=p.Id) SizeList
                FROM Products p JOIN Makers m ON m.Id=p.MakerId
                JOIN Suppliers s ON s.Id=p.SupplierId JOIN Categories c ON c.Id=p.CategoryId ORDER BY p.Id").Rows.Cast<DataRow>();
            if (!Staff) return rows.ToArray();
            if (supplier>0) rows=rows.Where(r=>(int)r["SupplierId"]==supplier);
            foreach (var word in search.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))
                rows=rows.Where(r=>r.ItemArray.OfType<string>().Any(t=>t.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0));
            if (sort>0)
            {
                var column=new[]{"Stock","Price","Discount"}[(sort-1)/2];
                rows=sort%2==1?rows.OrderBy(r=>r[column]):rows.OrderByDescending(r=>r[column]);
            }
            return rows.ToArray();
        }
        public DataRow[] Orders()
        {
            if (!Staff) throw new UnauthorizedAccessException();
            var orders = Read(@"SELECT o.*,u.FullName,p.Name Address,s.Name State,
                (SELECT STRING_AGG(CONCAT(t.Sku, N' × ', i.Quantity), N', ') WITHIN GROUP (ORDER BY t.Id)
                 FROM Items i JOIN Products t ON t.Id=i.ProductId WHERE i.OrderId=o.Id) Parts
                FROM Orders o JOIN Users u ON u.Id=o.UserId JOIN Points p ON p.Id=o.PointId
                JOIN Statuses s ON s.Id=o.StatusId ORDER BY o.Id");
            orders.Columns.Add("Purchase", typeof(string));
            var details = Read(@"SELECT i.OrderId, i.Quantity, p.CategoryId,
                p.SupplierId, p.Price, p.Discount
                FROM Items i JOIN Products p ON p.Id=i.ProductId");
            var groups = details.Rows.Cast<DataRow>().ToLookup(r => (int)r["OrderId"]);
            foreach (DataRow order in orders.Rows)
            {
                var amounts = groups[(int)order["Id"]].Select(r =>
                    WSUniversalLib.Calculation.GetQuantityForOrder(
                        (int)r["CategoryId"], (int)r["SupplierId"], (int)r["Quantity"],
                        Convert.ToSingle(r["Price"]), (int)r["Discount"])).ToArray();
                order["Purchase"] = amounts.Length == 0 || amounts.Any(x => x < 0)
                    ? "нет расчёта" : amounts.Sum(x => (long)x).ToString("N0");
            }
            return orders.Rows.Cast<DataRow>().ToArray();
        }
        private void RequireAdmin()
        {
            if (!Admin) throw new UnauthorizedAccessException("Доступ только администратору.");
        }
        public void Delete(bool order,int id)
        {
            RequireAdmin();
            if (!order && Read("SELECT 1 FROM Items WHERE ProductId=@p0",id).Rows.Count>0)
                throw new InvalidOperationException("Товар входит в заказ. Удаление невозможно.");
            Read(order?"DELETE FROM Orders WHERE Id=@p0":"DELETE FROM Products WHERE Id=@p0",id);
        }
        public int SaveProduct(int id,Dictionary<int,int> sizes,params object[] fields)
        {
            RequireAdmin();
            string sql=id==0?
                "INSERT Products OUTPUT INSERTED.Id VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10)":
                @"UPDATE Products SET Sku=@p0,Name=@p1,Unit=@p2,Price=@p3,SupplierId=@p4,MakerId=@p5,
                CategoryId=@p6,Discount=@p7,SizeRange=@p8,Description=@p9,Photo=@p10 OUTPUT INSERTED.Id WHERE Id=@p11";
            if (sizes.Count==0) throw new Exception("Укажите хотя бы один размер.");
            using (var cn=new SqlConnection(Server+Name))
            {
                cn.Open();
                using (var tx=cn.BeginTransaction())
                {
                    var args=fields.Concat(new object[]{id}).ToArray();
                    id=(int)Command(cn,tx,sql,args).ExecuteScalar();
                    Command(cn,tx,"DELETE Sizes WHERE ProductId=@p0",new object[]{id}).ExecuteNonQuery();
                    foreach(var size in sizes)
                        Command(cn,tx,"INSERT Sizes VALUES(@p0,@p1,@p2)",new object[]{id,size.Key,size.Value}).ExecuteNonQuery();
                    tx.Commit();
                    return id;
                }
            }
        }
        /// <summary>Заголовок и строки записываются вместе. При ошибке любой позиции изменения откатываются.</summary>
        public int SaveOrder(int id,int user,int point,DateTime placed,DateTime delivery,int code,int status,Dictionary<int,int> items)
        {
            RequireAdmin();
            if (items.Count==0 || delivery<placed || code<1) throw new Exception("Проверьте состав, даты и код выдачи.");
            using (var cn=new SqlConnection(Server+Name))
            {
                cn.Open();
                using (var tx=cn.BeginTransaction())
                {
                    var sql=id==0?"INSERT Orders OUTPUT INSERTED.Id VALUES(@p0,@p1,@p2,@p3,@p4,@p5)":
                        "UPDATE Orders SET UserId=@p0,PointId=@p1,Placed=@p2,Delivery=@p3,Code=@p4,StatusId=@p5 OUTPUT INSERTED.Id WHERE Id=@p6";
                    id=(int)Command(cn,tx,sql,new object[]{user,point,placed,delivery,code,status,id}).ExecuteScalar();
                    Command(cn,tx,"DELETE Items WHERE OrderId=@p0",new object[]{id}).ExecuteNonQuery();
                    foreach (var pair in items)
                        Command(cn,tx,"INSERT Items VALUES(@p0,@p1,@p2)",new object[]{id,pair.Key,pair.Value}).ExecuteNonQuery();
                    tx.Commit();
                    return id;
                }
            }
        }
    }
}
