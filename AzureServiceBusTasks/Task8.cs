using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace AzureServiceBusTasks
{
    internal class Task8
    {
        static async Task Send(ServiceBusClient client, string queue)
        {
            ServiceBusSender sender = client.CreateSender(queue);
            dynamic data = new[]
            {
                new {name = "Einstein", firstName = "Albert"},
                new {name = "Heisenberg", firstName = "Werner"},
                new {name = "Curie", firstName = "Marie"},
                new {name = "Hawking", firstName = "Steven"},
                new {name = "Newton", firstName = "Isaac"},
                new {name = "Einstein", firstName = "Albert"},
                new {name = "Heisenberg", firstName = "Werner"},
                new {name = "Curie", firstName = "Marie"},
                new {name = "Hawking", firstName = "Steven"},
                new {name = "Newton", firstName = "Isaac"}
            };
            for (int i = 0; i < data.Length; i++)
            {
                string json = JsonSerializer.Serialize(data[i]);

                ServiceBusMessage message = new ServiceBusMessage(
                    Encoding.UTF8.GetBytes(json))
                {
                    MessageId = i.ToString()
                };
                await sender.SendMessageAsync(message);

                Console.WriteLine($"Sent: {json}");
            }
            await sender.CloseAsync();
        }
        public static async Task Prefetch()
        {
            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();


            string queuename = config["ServiceBus:QueueName2"]!;
            string fullyQualifiedNamespace = config["ServiceBus:FullyQualifiedNamespace"]!;
            try
            {
                await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
                await Send(client, queuename);
                int prefetchCount = 15;
                ServiceBusReceiverOptions options = new ServiceBusReceiverOptions()
                {
                    PrefetchCount = prefetchCount,
                    ReceiveMode = ServiceBusReceiveMode.PeekLock // PeekLock is the default
                };
                ServiceBusReceiver receiver = client.CreateReceiver(queuename, options);
                //IReadOnlyList<ServiceBusReceivedMessage> receivedMessages = 
                    //    await receiver.ReceiveMessagesAsync(maxMessages: prefetchCount);

                // all lock is aquired for all 10 messages on first fetch due to prefetch they may expire before completion of their processing
                for (int i = 0; i < 10; i++)
                {
                    var msg = await receiver.ReceiveMessageAsync();
                    if(msg == null)
                    {
                        Console.WriteLine("no more messages");
                        break;
                    }
                    Console.WriteLine($"Received {msg?.MessageId}");
                    await Task.Delay(2000); // simulate work
                    await receiver.CompleteMessageAsync(msg);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }
    }
}
