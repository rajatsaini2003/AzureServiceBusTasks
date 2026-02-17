using System;

namespace AzureServiceBusTasks
{
    class Program
    {
        static async Task Main(string[] args)
        {
            //await TASK1Send.Run();
            //await TASK1Recieve.Run();
            //await Task2.Send();
            //await Task2.Recieve();
            //await Task3.CreateSubsAction();
            //await Task3.Send();
            //await Task3.Recieve();
            //await Task4.Peek();
            //await Task5and7.Send();
            //await Task5and7.Defer();
            //await Task6.Run();
            //await Task8.Prefetch();
            //await Task10.Run();
            //await Task11.Batch();
            await Task11.Delete();
        }
    }

}