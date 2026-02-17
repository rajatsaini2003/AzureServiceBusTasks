using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;
using System.Transactions;


namespace AzureServiceBusTasks
{
    internal class Task10
    {
        public static async Task Run()
        {
            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();


            string queueName = config["ServiceBus:QueueName"]!;
            string queueName2 = config["ServiceBus:QueueName2"]!;
            string topicName = config["ServiceBus:TopicName"]!;
            string fullyQualifiedNamespace = config["ServiceBus:FullyQualifiedNamespace"]!;
            ServiceBusClientOptions options = new()
            {
                EnableCrossEntityTransactions = true
            };

            await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential(), options);
            ServiceBusReceiver receiverA = await client.AcceptNextSessionAsync(queueName);
            ServiceBusSender senderB = client.CreateSender(queueName2);
            ServiceBusSender senderC = client.CreateSender(topicName);
            ServiceBusReceivedMessage receivedMessage = await receiverA.ReceiveMessageAsync();
            if (receivedMessage == null)
            {
                Console.WriteLine("No message received.");
                return;
            }
            Console.WriteLine(receivedMessage.ToString());
            using (var ts = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
            {
                await receiverA.CompleteMessageAsync(receivedMessage);
                await senderB.SendMessageAsync(new ServiceBusMessage("hi"));
                await senderC.SendMessageAsync(new ServiceBusMessage("hi"));
                ts.Complete();
            }   }
    }
}
