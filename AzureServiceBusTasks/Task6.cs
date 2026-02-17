using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
namespace AzureServiceBusTasks
{
    internal class Task6
    {
        public static async Task Send(ServiceBusClient client, string queue)
        {
            ServiceBusSender sender = client.CreateSender(queue);
            dynamic data = new[]
            {
                new {name = "Einstein", firstName = "Albert"},
                new {name = "Heisenberg", firstName = "Werner"},
                new {name = "Curie", firstName = "Marie"},
                new {name = "Hawking", firstName = "Steven"},
                new {name = "Newton", firstName = "Isaac"}
            };
            for(int i = 0; i < data.Length; i++)
            {
                string json = JsonSerializer.Serialize(data[i]);

                ServiceBusMessage message = new ServiceBusMessage(
                    Encoding.UTF8.GetBytes(json))
                {
                    ContentType = "application/json",
                    Subject = i % 2 == 0 ? "Scientist" : "Physicist",
                    MessageId = i.ToString()
                };
                message.ApplicationProperties["Quality"] = i<3?"Bad":"Worst";
                await sender.SendMessageAsync(message);

                Console.WriteLine($"Sent: {json}");
            }
            await sender.CloseAsync();
        }
        public static async Task Run()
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
                ServiceBusReceiver receiver = client.CreateReceiver(queuename);
                ServiceBusReceivedMessage message;
                Console.WriteLine("Dead Lettering Bad Messages");
                for (int i = 0; i < 5; i++)
                {
                    message = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5));
                    if(message.ApplicationProperties.TryGetValue("Quality",out var quality))
                    {
                        if (quality?.ToString() == "Bad"|| quality?.ToString() == "Worst")
                        {
                            await receiver.DeadLetterMessageAsync(
                                message,
                                deadLetterReason: $"{quality}Quality",
                                deadLetterErrorDescription: $"Message marked as {quality} quality");

                            Console.WriteLine($"Dead-lettered message: {message.MessageId}");
                            continue;
                        }
                    }
                }
                ServiceBusReceiver dlqReceiver = client.CreateReceiver(
                    queuename,
                    new ServiceBusReceiverOptions
                    {
                        SubQueue = SubQueue.DeadLetter
                    });
                ServiceBusSender sender = client.CreateSender(queuename);
                Console.WriteLine("Fetching Dead Lettered Messages");

                while (true)
                {
                    ServiceBusReceivedMessage dlqMessage =
                        await dlqReceiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5));

                    if (dlqMessage == null)
                    {
                        Console.WriteLine("No more DLQ messages.");
                        break;
                    }

                    Console.WriteLine($"DLQ message: {dlqMessage.MessageId}, Reason: {dlqMessage.DeadLetterReason}");

                    if (dlqMessage.DeadLetterReason == "BadQuality")
                    {
                        Console.WriteLine($"Fixing DLQ message: {dlqMessage.MessageId}");

                        ServiceBusMessage fixedMessage =
                            new ServiceBusMessage(dlqMessage.Body)
                            {
                                MessageId = Guid.NewGuid().ToString(),
                                ContentType = dlqMessage.ContentType
                            };

                        foreach (var prop in dlqMessage.ApplicationProperties)
                        {
                            fixedMessage.ApplicationProperties[prop.Key] = prop.Value;
                        }

                        fixedMessage.ApplicationProperties["Quality"] = "Good";

                        await sender.SendMessageAsync(fixedMessage);

                        Console.WriteLine("Fixed message sent back to queue.");
                    }

                    await dlqReceiver.CompleteMessageAsync(dlqMessage);
                    Console.WriteLine("Original DLQ message removed.");
                }


            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }

        } 
    }
}
