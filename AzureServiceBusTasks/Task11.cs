using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;
using Azure.Messaging.ServiceBus;
using Azure.Identity;

namespace AzureServiceBusTasks
{
    internal class Task11
    {
        public static async Task Delete()
        {
            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();


            string queueName = config["ServiceBus:QueueName3"]!;
            string fullyQualifiedNamespace = config["ServiceBus:FullyQualifiedNamespace"]!;
            await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
            ServiceBusReceiver receiver = client.CreateReceiver(queueName);
            ServiceBusReceivedMessage message;
            while (true)
            {
                message= await receiver.ReceiveMessageAsync();
                if(message == null)
                {
                    Console.WriteLine("No Messages left to delete");
                    break;
                }
                Console.WriteLine($"deleted message: {message}");
                await receiver.CompleteMessageAsync(message);
            }
        }
        public static async Task Batch()
        {
            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();


            string queueName = config["ServiceBus:QueueName2"]!;
            string fullyQualifiedNamespace = config["ServiceBus:FullyQualifiedNamespace"]!;
            await using ServiceBusClient client = new (fullyQualifiedNamespace,new DefaultAzureCredential());
            ServiceBusSender sender = client.CreateSender(queueName);

            var messages = new List<ServiceBusMessage>
            {
                new ServiceBusMessage("First message body"),
                new ServiceBusMessage("Second message body"),
                new ServiceBusMessage("Third message body")
            };
            try
            {
                await sender.SendMessagesAsync(messages);
                Console.WriteLine($"A batch of {messages.Count} messages has been published to the queue.");
            }
            catch (ServiceBusException ex)
            {
                Console.WriteLine($"Error sending messages: {ex.Message}");
            }
            finally
            {
                // Dispose of the sender and client
                await sender.DisposeAsync();
                await client.DisposeAsync();
            }
        }
    }
}
