using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using System;

namespace AzureServiceBusTasks
{
    class Task4
    {
        public static async Task Peek()
        {
            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();


            string queueName = config["ServiceBus:QueueName"]!;
            string fullyQualifiedNamespace = config["ServiceBus:FullyQualifiedNamespace"]!;
            await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
            ServiceBusReceiver receiver = client.CreateReceiver(queueName);

            var peekedMessages = await receiver.PeekMessagesAsync(maxMessages: 5);
            while (peekedMessages.Count > 0)
            {
                int counter = 0; // To get the sequence number of the last peeked message
                int countPeekedMessages = peekedMessages.Count;

                if (countPeekedMessages > 0)
                {
                    // For each peeked message, print the message body
                    foreach (ServiceBusReceivedMessage msg in peekedMessages)
                    {
                        Console.WriteLine(msg.Body);
                        counter++;
                    }
                    Console.WriteLine("Peek round complete");
                    Console.WriteLine("");
                }

                // Start receiving from the message after the last one
                var fromSeqNum = peekedMessages[counter - 1].SequenceNumber + 1;
                peekedMessages = await receiver.PeekMessagesAsync(maxMessages: 5, fromSequenceNumber: fromSeqNum);

            }
        }
    }
}
