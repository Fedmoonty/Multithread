namespace Multythreading1
{
    internal class Program
    {
        static void Main(string[] args)
        {
            List<Duplicated> items = new List<Duplicated>();

            for (int i = 1; i <= 20; i++)
            {
                items.Add(new Duplicated
                {
                    Id = i,
                    Data = $"Object #{i}"
                });
            }

            var serializer = new ParallelSerializer(items);

            serializer.SerializeInParallel("file1.json", "file2.json");
            serializer.MergeFilesAlternating("file1.json", "file2.json", "file3.json");

            serializer.ReadFileSingleThread("file3.json");
            serializer.ReadFileTwoThreads("file3.json");
            serializer.ReadFileTenThreadsLimited("file3.json");

            Console.WriteLine("Готово");
        }
    }
}
