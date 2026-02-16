using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace AzureServiceBusTasks
{
    class Task3
    {
        public static async Task CreateSubsAction()
        {
            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();


            string topicName = config["ServiceBus:TopicName"]!;
            string fullyQualifiedNamespace = config["ServiceBus:FullyQualifiedNamespace"]!;
            string subscriptionName = config["ServiceBus:subscriptionName2"]!;
            var adminClient = new ServiceBusAdministrationClient(fullyQualifiedNamespace,new DefaultAzureCredential());

            //// Create subscription with a SQL filter
            //await adminClient.CreateSubscriptionAsync(
            //    new CreateSubscriptionOptions(topicName, "ColorBlueSize10Orders"),
            //    new CreateRuleOptions(
            //        "BlueSize10Orders",
            //        new SqlRuleFilter("color = 'blue' AND quantity = 10")
            //    ));

            //// Create another subscription
            //await adminClient.CreateSubscriptionAsync(
            //    topicName,
            //    "ColorRed");

            //// Remove default rule
            //await adminClient.DeleteRuleAsync(topicName, "ColorRed", "$Default");

            // Add rule with action
            await adminClient.CreateRuleAsync(
                topicName,
                subscriptionName,
                new CreateRuleOptions
                {
                    Name = "action1",
                    Filter = new SqlRuleFilter("sys.MessageId = 'Id5' OR Rank<=200 OR Rank >=800"),
                    Action = new SqlRuleAction("SET Rank = Rank / 2")
                });
        }
        public static async Task Send()
        {
            try
            {
                var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false)
                    .Build();

                string fullyQualifiedNamespace =config["ServiceBus:FullyQualifiedNamespace"]!;

                string topicName =config["ServiceBus:TopicName"]!;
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
                    message.ApplicationProperties["Rank"] = i * 100;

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

                string fullyQualifiedNamespace = config["ServiceBus:FullyQualifiedNamespace"]!;

                string topicName = config["ServiceBus:TopicName"]!;
                string subscriptionName = config["ServiceBus:subscriptionName2"]!;

                Console.WriteLine("Recieving Messages");

                await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
                Console.WriteLine("Connected to Azure Service bus using managed Identity");

                ServiceBusReceiver receiver = client.CreateReceiver(topicName, subscriptionName);
                ServiceBusReceivedMessage receivedMessage;
                do
                {
                    receivedMessage = await receiver.ReceiveMessageAsync();
                    if (receivedMessage == null) break;
                    Console.WriteLine($"Message recieved from topic {topicName} and subscription {subscriptionName} {receivedMessage.MessageId}: {receivedMessage.Body.ToString()}");
                    if (receivedMessage.ApplicationProperties.TryGetValue("Rank", out var rank))
                    {
                        Console.WriteLine($"Rank after action: {rank}");
                    }
                    await receiver.CompleteMessageAsync(receivedMessage);
                } while (receivedMessage != null);
                Console.WriteLine("No more messages in this sub.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }

        }

    }
}
