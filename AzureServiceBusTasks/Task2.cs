using System;
using System.Collections.Generic;
using System.Text;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;

namespace AzureServiceBusTasks
{
    class Task2
    {
        public static async Task Send()
        {
            try
            {
                var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();

                string fullyQualifiedNamespace =
                    config["ServiceBus:FullyQualifiedNamespace"]!;

                string topicName =
                    config["ServiceBus:TopicName"]!;
                Console.WriteLine("sending Messages");

                // since ServiceBusClient implements IAsyncDisposable we create it with "await using"
                await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
                Console.WriteLine("Connected to Azure Service bus using managed Identity");
                // create the sender
                ServiceBusSender sender = client.CreateSender(topicName);

                //create a session message that we can send
                for (int i = 0; i < 10; i++)
                {
                    ServiceBusMessage message = new(Encoding.UTF8.GetBytes($"Hello world!{i}"))
                    {
                         MessageId = $"Id{i}"
                    };
                    if (i % 2 == 1)
                    {
                        await sender.SendMessageAsync(message);
                    }
                    
                    // send the message
                    await sender.SendMessageAsync(message);
                }




            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }
        public static async Task Recieve()
        {
            try
            {
                var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

                string fullyQualifiedNamespace =
                    config["ServiceBus:FullyQualifiedNamespace"]!;

                string topicName =
                    config["ServiceBus:TopicName"]!;
                string subscriptionName = config["ServiceBus:subscriptionName"]!;

                Console.WriteLine("Recieving Messages");

                await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
                Console.WriteLine("Connected to Azure Service bus using managed Identity");

                ServiceBusReceiver receiver  = client.CreateReceiver(topicName, subscriptionName);
                ServiceBusReceivedMessage receivedMessage;
                do
                {
                    receivedMessage = await receiver.ReceiveMessageAsync();
                    if (receivedMessage == null) break;
                    Console.WriteLine($"Message recieved from topic {topicName} and subscription {subscriptionName} {receivedMessage.MessageId}: {receivedMessage.Body.ToString()}");
                    await receiver.CompleteMessageAsync(receivedMessage);
                } while(receivedMessage != null);
                Console.WriteLine("No more messages in this session.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }

        }

    }
}
