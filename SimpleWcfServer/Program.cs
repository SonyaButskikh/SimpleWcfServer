using System;
using System.Collections.Generic;
using System.Data.SQLite; // Подключается после установки NuGet-пакета
using System.IO;
using System.ServiceModel;
using System.ServiceModel.Description;

namespace SimpleWcfServer
{
    // ---------- Контракты ----------
    [ServiceContract]
    public interface INotesService
    {
        [OperationContract] List<NoteDto> GetAll();
        [OperationContract] int Add(NoteDto note);
        [OperationContract] void Update(NoteDto note);
        [OperationContract] void Delete(int id);
    }

    public class NoteDto
    {
        public int Id { get; set; }
        public string Title { get; set; }   // обязательное поле
        public string Text { get; set; }
    }

    // ---------- Реализация ----------
    public class NotesService : INotesService
    {
        private static readonly string DbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "notes.db");
        private static readonly string ConnStr = $"Data Source={DbPath};Version=3;";

        public NotesService() => EnsureDb();

        private static void EnsureDb()
        {
            if (!File.Exists(DbPath))
                SQLiteConnection.CreateFile(DbPath);

            using (var c = new SQLiteConnection(ConnStr))
            {
                c.Open();
                using (var cmd = c.CreateCommand())
                {
                    cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Notes(
    Id    INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    Text  TEXT
);
INSERT INTO Notes(Title, Text)
SELECT 'Пример заметки', 'Это первая заметка'
WHERE NOT EXISTS(SELECT 1 FROM Notes);
";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public List<NoteDto> GetAll()
        {
            var list = new List<NoteDto>();
            using (var c = new SQLiteConnection(ConnStr))
            {
                c.Open();
                using (var cmd = c.CreateCommand())
                {
                    cmd.CommandText = "SELECT Id, Title, Text FROM Notes ORDER BY Id";
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new NoteDto
                            {
                                Id = r.GetInt32(0),
                                Title = r.GetString(1),
                                Text = r.IsDBNull(2) ? null : r.GetString(2)
                            });
                        }
                    }
                }
            }
            return list;
        }

        public int Add(NoteDto note)
        {
            if (note == null || string.IsNullOrWhiteSpace(note.Title))
                throw new FaultException("Title обязателен.");

            using (var c = new SQLiteConnection(ConnStr))
            {
                c.Open();
                using (var cmd = c.CreateCommand())
                {
                    cmd.CommandText = "INSERT INTO Notes(Title, Text) VALUES(@t, @x); SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@t", note.Title.Trim());
                    cmd.Parameters.AddWithValue("@x", (object)note.Text ?? DBNull.Value);
                    long id = (long)cmd.ExecuteScalar();
                    return (int)id;
                }
            }
        }

        public void Update(NoteDto note)
        {
            if (note == null || note.Id <= 0)
                throw new FaultException("Некорректный Id.");

            using (var c = new SQLiteConnection(ConnStr))
            {
                c.Open();
                using (var cmd = c.CreateCommand())
                {
                    cmd.CommandText = "UPDATE Notes SET Title=@t, Text=@x WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@t", string.IsNullOrWhiteSpace(note.Title) ? throw new FaultException("Title обязателен.") : note.Title.Trim());
                    cmd.Parameters.AddWithValue("@x", (object)note.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@id", note.Id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void Delete(int id)
        {
            using (var c = new SQLiteConnection(ConnStr))
            {
                c.Open();
                using (var cmd = c.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM Notes WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }

    // ---------- Запуск WCF-хоста ----------
    internal class Program
    {
        static void Main()
        {
            var baseAddress = new Uri("http://localhost:8085/Notes"); // можно поменять порт при необходимости
            using (var host = new ServiceHost(typeof(NotesService), baseAddress))
            {
                // Endpoint: адрес + биндинг + контракт
                host.AddServiceEndpoint(typeof(INotesService), new BasicHttpBinding(), "");

                // Метаданные (WSDL)
                var smb = new ServiceMetadataBehavior { HttpGetEnabled = true };
                host.Description.Behaviors.Add(smb);
                host.AddServiceEndpoint(ServiceMetadataBehavior.MexContractName,
                    MetadataExchangeBindings.CreateMexHttpBinding(), "mex");

                host.Open();
                Console.WriteLine("📡 WCF-сервер запущен: " + baseAddress);
                Console.WriteLine("📄 WSDL: " + baseAddress + "?wsdl");
                Console.WriteLine("🗃️  База данных: " + Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "notes.db"));
                Console.WriteLine("Нажмите Enter для остановки...");
                Console.ReadLine();
                host.Close();
            }
        }
    }
}
