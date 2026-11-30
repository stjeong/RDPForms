using System;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace DPAPIEncrypt
{
    class Program
    {
        static byte[] entropy = { 0xbc, 0xc9, 0xa3, 0x53, 0xb2, 0x36 }; //the entropy
        
        [STAThread]
        static void Main(string[] args)
        {
            Console.Write("Plain text: ");
            string txt = GetHiddenConsoleInput();

            string enc = Encrypt(txt, args.Length == 0);

            Clipboard.SetText(enc);
        }

        // https://stackoverflow.com/questions/23433980/c-sharp-console-hide-the-input-from-console-window-while-typing
        private static string GetHiddenConsoleInput()
        {
            StringBuilder input = new StringBuilder();
            while (true)
            {
                var key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Enter) break;
                if (key.Key == ConsoleKey.Backspace && input.Length > 0) input.Remove(input.Length - 1, 1);
                else if (key.Key != ConsoleKey.Backspace) input.Append(key.KeyChar);
            }
            return input.ToString();
        }

        static string Encrypt(string text, bool useCurrentUser)
        {
            // first, convert the text to byte array 
            byte[] originalText = Encoding.Unicode.GetBytes(text);

            // then use Protect() to encrypt your data 
            byte[] encryptedText = ProtectedData.Protect(originalText, entropy,
                (useCurrentUser == true) ? DataProtectionScope.CurrentUser : DataProtectionScope.LocalMachine);

            //and return the encrypted message 
            return Convert.ToBase64String(encryptedText);
        }

    }
}
