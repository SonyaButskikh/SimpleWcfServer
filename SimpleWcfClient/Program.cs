using System;
using System.Collections.Generic;
using System.ServiceModel;
using SimpleWcfServer; // Контракты и DTO из сервера

namespace SimpleWcfClient
{
    internal class Program
    {
        static void Main()
        {
            var binding = new BasicHttpBinding();
            var endpoint = new EndpointAddress("http://localhost:8085/Notes");

            var factory = new ChannelFactory<INotesService>(binding, endpoint);
            var svc = factory.CreateChannel();

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("==== Меню ====");
                Console.WriteLine("1) Показать все");
                Console.WriteLine("2) Добавить");
                Console.WriteLine("3) Обновить");
                Console.WriteLine("4) Удалить");
                Console.WriteLine("0) Выход");
                Console.Write("Выбор: ");
                var key = Console.ReadLine();

                try
                {
                    switch (key)
                    {
                        case "1": ShowAll(svc); break;
                        case "2": Add(svc); break;
                        case "3": Update(svc); break;
                        case "4": Delete(svc); break;
                        case "0":
                            Close(factory, svc);
                            return;
                        default:
                            Console.WriteLine("Неизвестная команда.");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Ошибка: " + ex.Message);
                }
            }
        }

        static void ShowAll(INotesService svc)
        {
            var list = svc.GetAll();
            if (list.Count == 0)
            {
                Console.WriteLine("(пусто)");
                return;
            }

            Console.WriteLine("Id | Title | Text");
            foreach (var note in list)
            {
                Console.WriteLine($"{note.Id} | {note.Title} | {note.Text}");
            }
        }

        static void Add(INotesService svc)
        {
            Console.Write("Title: ");
            var title = Console.ReadLine();
            Console.Write("Text: ");
            var text = Console.ReadLine();

            var id = svc.Add(new NoteDto { Title = title, Text = text });
            Console.WriteLine($"Добавлено. Id = {id}");
        }

        static void Update(INotesService svc)
        {
            Console.Write("Id: ");
            if (!int.TryParse(Console.ReadLine(), out var id) || id <= 0)
            {
                Console.WriteLine("Некорректный Id.");
                return;
            }

            Console.Write("New Title: ");
            var title = Console.ReadLine();
            Console.Write("New Text: ");
            var text = Console.ReadLine();

            svc.Update(new NoteDto { Id = id, Title = title, Text = text });
            Console.WriteLine("Обновлено.");
        }

        static void Delete(INotesService svc)
        {
            Console.Write("Id для удаления: ");
            if (!int.TryParse(Console.ReadLine(), out var id) || id <= 0)
            {
                Console.WriteLine("Некорректный Id.");
                return;
            }

            svc.Delete(id);
            Console.WriteLine("Удалено.");
        }

        static void Close(ChannelFactory<INotesService> factory, INotesService svc)
        {
            try { (svc as IClientChannel)?.Close(); } catch { }
            try { factory?.Close(); } catch { }
        }
    }
}
