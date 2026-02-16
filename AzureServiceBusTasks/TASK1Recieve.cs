using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;


namespace AzureServiceBusTasks
{
    class TASK1Recieve
    {

        public static async Task Run()
        {
            try
            {
                var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

                string fullyQualifiedNamespace =
                    config["ServiceBus:FullyQualifiedNamespace"]!;

                string queueName =
                    config["ServiceBus:QueueName"]!;
                Console.WriteLine("Recieving Messages");
                // since ServiceBusClient implements IAsyncDisposable we create it with "await using"
                await using ServiceBusClient client = new(fullyQualifiedNamespace, new DefaultAzureCredential());
                Console.WriteLine("Connected to Azure Service bus using managed Identity");

                // create a session receiver that we can use to receive the message. Since we don't specify a
                // particular session, we will get the next available session from the service.
                ServiceBusSessionReceiver receiver = await client.AcceptNextSessionAsync(queueName);

                for (int i = 0; i < 5; i++)
                {
                    ServiceBusReceivedMessage receivedMessage = await receiver.ReceiveMessageAsync();
                    if (receivedMessage == null)
                    {
                        Console.WriteLine("No more messages in this session.");
                        break;
                    }
                    Console.WriteLine($"Message {i} recieved from session {receivedMessage.SessionId}: {receivedMessage}");
                    await Task.Delay(TimeSpan.FromSeconds(3));
                    await receiver.RenewSessionLockAsync();
                    await receiver.CompleteMessageAsync(receivedMessage);
                }


                // we can also set arbitrary session state using this receiver
                // the state is specific to the session, and not any particular message
                await receiver.SetSessionStateAsync(new BinaryData("some state"));

                // the state can be retrieved for the session as well
                BinaryData state = await receiver.GetSessionStateAsync();
                Console.WriteLine(state.ToString());
                await receiver.CloseAsync();

                ServiceBusSessionReceiver receiver2 = await client.AcceptSessionAsync(queueName, "mySessionId2");

                for (int i = 0; i < 5; i++)
                {
                    ServiceBusReceivedMessage receivedMessage = await receiver2.ReceiveMessageAsync();
                    if (receivedMessage == null)
                    {
                        Console.WriteLine("No more messages in this session.");
                        break;
                    }
                    Console.WriteLine(
                    $"Message {i} received from session {receivedMessage.SessionId}: {receivedMessage.Body.ToString()}");

                    await receiver2.CompleteMessageAsync(receivedMessage);
                }
                await receiver2.CloseAsync();

            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }

        }
    }
}
