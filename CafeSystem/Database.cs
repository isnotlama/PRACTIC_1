using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CafeSystem
{
    public class Database
    {
        private string connectionString = "Server=localhost;Database=cafe;Uid=root;Pwd=root;Port=3306;";

        public List<MenuItem> GetMenu()
        {
            var list = new List<MenuItem>();
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT id, category, name, quantity, price FROM menu";
                using (var cmd = new MySqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new MenuItem
                        {
                            Id = reader.GetInt32("id"),
                            Category = reader.GetString("category"),
                            Name = reader.GetString("name"),
                            Quantity = reader.GetInt32("quantity"),
                            Price = reader.GetDecimal("price")
                        });
                    }
                }
            }
            return list;
        }

        public void AddMenuItem(string category, string name, int quantity, decimal price)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                string sql = "INSERT INTO menu(category,name,quantity,price) VALUES(@c,@n,@q,@p)";
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@c", category);
                    cmd.Parameters.AddWithValue("@n", name);
                    cmd.Parameters.AddWithValue("@q", quantity);
                    cmd.Parameters.AddWithValue("@p", price);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void UpdateMenuItem(int id, string category, string name, int quantity, decimal price)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                string sql = "UPDATE menu SET category=@c, name=@n, quantity=@q, price=@p WHERE id=@id";
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@c", category);
                    cmd.Parameters.AddWithValue("@n", name);
                    cmd.Parameters.AddWithValue("@q", quantity);
                    cmd.Parameters.AddWithValue("@p", price);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteMenuItem(int id)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM menu WHERE id=@id";
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void CreateOrder(Dictionary<int, int> menuIdToQuantity)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        decimal total = 0m;
                        foreach (var kv in menuIdToQuantity)
                        {
                            int menuId = kv.Key;
                            int qty = kv.Value;
                            string qPrice = "SELECT price, quantity FROM menu WHERE id=@id FOR UPDATE";
                            using (var cmdP = new MySqlCommand(qPrice, conn, tran))
                            {
                                cmdP.Parameters.AddWithValue("@id", menuId);
                                using (var r = cmdP.ExecuteReader())
                                {
                                    if (r.Read())
                                    {
                                        decimal price = r.GetDecimal("price");
                                        int available = r.GetInt32("quantity");
                                        if (available < qty)
                                            throw new Exception($"Недостатньо товару (id={menuId}). Доступно: {available}, запитано: {qty}");
                                        total += price * qty;
                                    }
                                    else
                                    {
                                        throw new Exception($"Позиція з id={menuId} не знайдена.");
                                    }
                                }
                            }
                        }

                        string insertOrder = "INSERT INTO orders (total) VALUES (@total)";
                        long orderId;
                        using (var cmdO = new MySqlCommand(insertOrder, conn, tran))
                        {
                            cmdO.Parameters.AddWithValue("@total", total);
                            cmdO.ExecuteNonQuery();
                            orderId = cmdO.LastInsertedId;
                        }

                        foreach (var kv in menuIdToQuantity)
                        {
                            int menuId = kv.Key;
                            int qty = kv.Value;

                            decimal price;
                            using (var cmdP = new MySqlCommand("SELECT price FROM menu WHERE id=@id", conn, tran))
                            {
                                cmdP.Parameters.AddWithValue("@id", menuId);
                                price = Convert.ToDecimal(cmdP.ExecuteScalar());
                            }

                            using (var cmdI = new MySqlCommand("INSERT INTO order_items (order_id, menu_id, quantity, price) VALUES (@oid,@mid,@q,@p)", conn, tran))
                            {
                                cmdI.Parameters.AddWithValue("@oid", orderId);
                                cmdI.Parameters.AddWithValue("@mid", menuId);
                                cmdI.Parameters.AddWithValue("@q", qty);
                                cmdI.Parameters.AddWithValue("@p", price);
                                cmdI.ExecuteNonQuery();
                            }

                            using (var cmdU = new MySqlCommand("UPDATE menu SET quantity = quantity - @q WHERE id=@id", conn, tran))
                            {
                                cmdU.Parameters.AddWithValue("@q", qty);
                                cmdU.Parameters.AddWithValue("@id", menuId);
                                cmdU.ExecuteNonQuery();
                            }
                        }

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }
        }

        // ----------------- Користувачі: реєстрація / аутентифікація -----------------

        // Перевіряє, чи існує користувач з таким email
        public bool UserExists(string email)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT COUNT(*) FROM users WHERE email=@e";
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@e", email);
                    long cnt = Convert.ToInt64(cmd.ExecuteScalar());
                    return cnt > 0;
                }
            }
        }

        // Створює користувача з сольованим хешем пароля
        public void CreateUser(string email, string password, bool isAdmin = false)
        {
            // Генеруємо сіль і хеш
            byte[] salt = GenerateSalt();
            byte[] hash = HashPassword(password, salt);

            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                string sql = "INSERT INTO users (email, password_hash, password_salt, is_admin) VALUES (@e,@h,@s,@a)";
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@e", email);
                    cmd.Parameters.AddWithValue("@h", hash);
                    cmd.Parameters.AddWithValue("@s", salt);
                    cmd.Parameters.AddWithValue("@a", isAdmin ? 1 : 0);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void CreateAdminIfNotExists(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email не може бути порожнім.", nameof(email));
            if (string.IsNullOrEmpty(password) || password.Length < 6)
                throw new ArgumentException("Пароль має бути щонайменше 6 символів.", nameof(password));

            // Якщо користувач вже існує — нічого не робимо
            if (UserExists(email)) return;

            // CreateUser генерує сіль і хеш і зберігає is_admin = true
            CreateUser(email, password, isAdmin: true);
        }

        // Аутентифікація: повертає User якщо успішно, інакше null
        public User AuthenticateUser(string email, string password)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT id, password_hash, password_salt, is_admin FROM users WHERE email=@e";
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@e", email);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read()) return null;

                        int id = reader.GetInt32("id");
                        byte[] storedHash = (byte[])reader["password_hash"];
                        byte[] storedSalt = (byte[])reader["password_salt"];
                        bool isAdmin = reader.GetInt32("is_admin") == 1;

                        byte[] computed = HashPassword(password, storedSalt);
                        if (CompareBytes(storedHash, computed))
                        {
                            return new User { Id = id, Email = email, IsAdmin = isAdmin };
                        }
                        else
                        {
                            return null;
                        }
                    }
                }
            }
        }

        // ----------------- Хешування паролів (PBKDF2) -----------------
        private byte[] GenerateSalt(int size = 32)
        {
            using (var rng = new RNGCryptoServiceProvider())
            {
                var salt = new byte[size];
                rng.GetBytes(salt);
                return salt;
            }
        }

        private byte[] HashPassword(string password, byte[] salt, int iterations = 100_000, int hashByteSize = 32)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(hashByteSize);
            }
        }

        private bool CompareBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            bool eq = true;
            for (int i = 0; i < a.Length; i++) eq &= (a[i] == b[i]);
            return eq;
        }
    }
}
