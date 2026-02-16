using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;


namespace AzureServiceBusTasks
{
    class TASK1Send
    {
        public static async Task Run()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            string fullyQualifiedNamespace =
                config["ServiceBus:FullyQualifiedNamespace"]!;

            string queueName =
                config["ServiceBus:QueueName"]!;
            try
            {
                Console.WriteLine("sending Messages");

                // since ServiceBusClient implements IAsyncDisposable we create it with "await using"
                await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
                Console.WriteLine("Connected to Azure Service bus using managed Identity");
                // create the sender
                ServiceBusSender sender = client.CreateSender(queueName);

                //create a session message that we can send
                for (int i = 0; i < 10; i++)
                {
                    ServiceBusMessage message;
                    if (i % 2 == 1)
                    {
                        message = new(Encoding.UTF8.GetBytes($"Hello world!{i}"))
                        {
                            SessionId = "mySessionId"
                        };
                    }
                    else
                    {
                        message = new(Encoding.UTF8.GetBytes($"Hello world!{i}"))
                        {
                            SessionId = "mySessionId2"
                        };
                    }
                    // send the message
                    await sender.SendMessageAsync(message);
                    }


                    

            }
            catch (Exception ex) { 
                Console.WriteLine(ex.ToString());
            }

        }
    }
}
