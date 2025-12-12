using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Multythreading1
{
    public class ParallelSerializer
    {
        private readonly List<Duplicated> _items;

        public ParallelSerializer(List<Duplicated> items)
        {
            _items = items;
        }

        public void SerializeInParallel(string file1, string file2)
        {
            var part1 = _items.GetRange(0, 10);

            var part2 = _items.GetRange(10, 10);

            Task t1 = Task.Run(() => SerializeToFile(part1, file1));
            Task t2 = Task.Run(() => SerializeToFile(part2, file2));

            Task.WaitAll(t1, t2);
        }

        private void SerializeToFile(List<Duplicated> data, string filePath)
        {
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(filePath, json);
        }

        public void MergeFilesAlternating(string file1, string file2, string file3)
        {
            SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);

            List<Duplicated>? list1 = null;
            List<Duplicated>? list2 = null;

            Task t1 = Task.Run(() =>
            {
                list1 = ReadFile(file1);
            });

            Task t2 = Task.Run(() =>
            {
                list2 = ReadFile(file2);
            });

            Task.WaitAll(t1, t2);

            if (list1 == null || list2 == null)
                throw new Exception("Ошибка чтения файлов");


            using FileStream fs = new FileStream(file3, FileMode.Create, FileAccess.Write);
            using StreamWriter writer = new StreamWriter(fs);

            int count = Math.Min(list1.Count, list2.Count);

            for (int i = 0; i < count; i++)
            {
                semaphore.Wait();
                writer.WriteLine(JsonSerializer.Serialize(list1[i]));
                semaphore.Release();

                semaphore.Wait();
                writer.WriteLine(JsonSerializer.Serialize(list2[i]));
                semaphore.Release();
            }
        }

        private List<Duplicated> ReadFile(string filePath)
        {
            string json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<List<Duplicated>>(json)
                   ?? new List<Duplicated>();
        }
        public void ReadFileSingleThread(string file3)
        {
            Console.WriteLine("=== Чтение одним потоком ===");

            Stopwatch sw = Stopwatch.StartNew();

            string[] lines = File.ReadAllLines(file3);

            foreach (var line in lines)
            {
                Console.WriteLine(line);
            }

            sw.Stop();
            Console.WriteLine($"Время выполнения: {sw.ElapsedMilliseconds} мс");
        }

        public void ReadFileTwoThreads(string file3)
        {
            Console.WriteLine("\n=== Чтение двумя потоками ===");

            Stopwatch sw = Stopwatch.StartNew();

            string[] lines = File.ReadAllLines(file3);
            int mid = lines.Length / 2;

            string[] part1 = new ArraySegment<string>(lines, 0, mid).ToArray();
            string[] part2 = new ArraySegment<string>(lines, mid, lines.Length - mid).ToArray();

            Task t1 = Task.Run(() =>
            {
                Console.WriteLine("\n--- Поток 1 (первая половина) ---");
                foreach (var line in part1)
                    Console.WriteLine(line);
            });

            Task t2 = Task.Run(() =>
            {
                Console.WriteLine("\n--- Поток 2 (вторая половина) ---");
                foreach (var line in part2)
                    Console.WriteLine(line);
            });

            Task.WaitAll(t1, t2);

            sw.Stop();
            Console.WriteLine($"Время выполнения: {sw.ElapsedMilliseconds} мс");
        }

        public void ReadFileTenThreadsLimited(string file3)
        {
            Console.WriteLine("\n=== Чтение 10 потоками ===");

            Stopwatch sw = Stopwatch.StartNew();

            string[] lines = File.ReadAllLines(file3);

            SemaphoreSlim semaphore = new SemaphoreSlim(5);

            List<Task> tasks = new List<Task>();

            for (int i = 1; i <= 10; i++)
            {
                int threadId = i;

                tasks.Add(Task.Run(async () =>
                {
                    await semaphore.WaitAsync();

                    try
                    {
                        Console.WriteLine($"\n--- Поток {threadId} начал чтение ---");

                        Stopwatch localSw = Stopwatch.StartNew();

                        foreach (var line in lines)
                            Console.WriteLine($"[Поток {threadId}] {line}");

                        localSw.Stop();
                        Console.WriteLine($"Поток {threadId} завершил за {localSw.ElapsedMilliseconds} мс");
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }));
            }

            Task.WaitAll(tasks.ToArray());

            sw.Stop();
            Console.WriteLine($"\nОбщее время выполнения: {sw.ElapsedMilliseconds} мс");
        }
    }
}
