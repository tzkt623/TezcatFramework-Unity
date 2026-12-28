using tezcat.Framework.Core;

namespace tezcat.Framework.Test
{
    public abstract class TezBaseTest : ITezCloseable
    {
        public string name { get; }

        public TezBaseTest(string name)
        {
            this.name = name;
        }

        public abstract void run();
        public abstract void init();

        public void close()
        {
            this.onClose();
        }

        protected abstract void onClose();

        protected static void check(string message, Action<List<string>> run, params string[] wished)
        {
            List<string> strings = new List<string>();
            run(strings);

            bool flag = strings.Count != 0;
            for (int i = 0; i < strings.Count; i++)
            {
                if (strings[i].ToLower() != wished[i])
                {
                    flag = false;
                    break;
                }
            }

            if (flag)
            {
                Console.WriteLine($"[OK] {string.Concat(message, string.Join(",", wished))}");
            }
            else
            {
                Console.WriteLine($"[ER] {string.Concat(message, string.Join(",", wished))}");
            }
        }

        protected static void check(List<string> runtime, string message, params string[] wished)
        {
            bool flag = runtime.Count != 0;
            for (int i = 0; i < runtime.Count; i++)
            {
                if (runtime[i] != message)
                {
                    flag = false;
                    break;
                }
            }

            if (flag)
            {
                Console.WriteLine($"[OK] {string.Concat(message, wished)}");
            }
            else
            {
                Console.WriteLine($"[ER] {string.Concat(message, wished)}");
            }
        }
    }
}