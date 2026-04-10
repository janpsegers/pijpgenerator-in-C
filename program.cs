using System;
using System.Windows.Forms;
using OrganPipeApp;

namespace OrganPipeApp
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Initialiseert de Windows Forms configuratie voor .NET (hoge resolutie, visuele stijlen)
            ApplicationConfiguration.Initialize();
            
            // Start de applicatie met jouw gecreëerde Form
            Application.Run(new OrganPipeForm());
        }
    }
}
