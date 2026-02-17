using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace AzureServiceBusTasks
{
    class Task5and7
    {
        public static async Task Send()
        {
            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();


            string queuename = config["ServiceBus:QueueName2"]!;
            string fullyQualifiedNamespace = config["ServiceBus:FullyQualifiedNamespace"]!;
            try
            {
                Console.WriteLine("Sending Messages to SB");
                await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
                Console.WriteLine("Connected To Service Bus using MI");
                ServiceBusSender sender = client.CreateSender(queuename);

                //create a session message that we can send
                for (int i = 0; i < 10; i++)
                {
                    ServiceBusMessage message = new(Encoding.UTF8.GetBytes($"Hello world!{i}"))
                    {
                        MessageId = $"{i}"
                    };
                    // send the message
                    await sender.SendMessageAsync(message);
                    Console.WriteLine($"Sent Message To Service Bus: {message.MessageId}");
                }
                await sender.CloseAsync();
                Console.WriteLine("All messages sent and sender closed.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }
        public static async Task Defer()
        {
            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();

            string queueName = config["ServiceBus:QueueName2"]!;
            string fullyQualifiedNamespace = config["ServiceBus:FullyQualifiedNamespace"]!;
            List<long> deferredSequenceNumbers = new List<long>();
            try
            {
                Console.WriteLine("Receiving Message from SB");
                await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
                Console.WriteLine("Connected To Service Bus using MI");
                ServiceBusReceiver receiver = client.CreateReceiver( queueName, new ServiceBusReceiverOptions
                {
                    ReceiveMode=ServiceBusReceiveMode.PeekLock
                });

                ServiceBusReceivedMessage receivedMessage = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(1));
                while(receivedMessage  != null)
                {
                    if (receivedMessage.MessageId == "0")
                    {
                        // deferr message
                        deferredSequenceNumbers.Add(receivedMessage.SequenceNumber);
                        await receiver.DeferMessageAsync(receivedMessage);
                        Console.WriteLine($"Deferred message with Sequence Number: {receivedMessage.SequenceNumber}");
                    }
                    else if (receivedMessage.MessageId == "1" && receivedMessage.DeliveryCount<3)
                    {
                        // Abandon
                        await receiver.AbandonMessageAsync(receivedMessage);
                        Console.WriteLine($"Abandoned message with Sequence Number: {receivedMessage.SequenceNumber}");

                    }
                    else if (receivedMessage.MessageId == "2")
                    {
                        // Dead letter
                        await receiver.DeadLetterMessageAsync(receivedMessage);
                        Console.WriteLine($"DeadLettered message with Sequence Number: {receivedMessage.SequenceNumber}");
                    }
                    else
                    {
                        Console.WriteLine($"Processing message with Sequence Number: {receivedMessage.SequenceNumber}");
                        await receiver.CompleteMessageAsync(receivedMessage);
                    }

                    receivedMessage = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(1));
                }
                if( deferredSequenceNumbers.Count > 0 )
                {
                    Console.WriteLine($"Processing Deferred Messages");
                    foreach (long sequenceNumber in deferredSequenceNumbers)
                    {
                        ServiceBusReceivedMessage deferredMessage = await receiver.ReceiveDeferredMessageAsync(sequenceNumber); 
                        Console.WriteLine($"Processing message with Sequence Number: {deferredMessage.SequenceNumber}");
                        await receiver.CompleteMessageAsync(deferredMessage);
                    }
                }
            } catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            

        }

        
        
    }
}
