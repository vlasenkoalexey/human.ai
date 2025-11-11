using DavidFDev.DevConsole;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Microsoft.SemanticKernel.AI.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AI.OpenAI.ChatCompletion;
using System;
using System.Threading.Tasks;
using System.Linq;
using AiToolbox;
using AdvancedInputFieldSamples;
using Unity.VisualScripting;
using Assets;

public class DebugSceneScript : MonoBehaviour
{

    private OpenAIChatCompletion openAIChatCompletion;
    private ChatHistory chatHistory;

    // Start is called before the first frame update
    void Start()
    {
        DevConsole.AddCommand(Command.Create<string>(
          name: "dummy",
          aliases: "dummy",
          helpText: "Display a message in the dev console",
          p1: Parameter.Create(
            name: "message",
            helpText: "Message to display"
          ),
          callback: (string message) => DevConsole.Log("started with parameter:" + message)
        ));

        DevConsole.AddCommand(Command.Create<string>(
          name: "test",
          aliases: "",
          helpText: "test chatgpt",
          p1: Parameter.Create(
            name: "message",
            helpText: "Message to display"
          ),
          callback: (string message) => {
              _ = OpenAIChatSampleAsync();
          }
        ));

        DevConsole.AddCommand(Command.Create<string>(
          name: "chatgpt",
          aliases: "m",
          helpText: "send message to chatgpt",
          p1: Parameter.Create(
            name: "message",
            helpText: "Message to display"
          ),
          callback: async (string message) => {
              chatHistory.AddUserMessage(message);
              await MessageOutputAsync(chatHistory);
              string reply = await openAIChatCompletion.GenerateMessageAsync(chatHistory);
              chatHistory.AddAssistantMessage(reply);
              await MessageOutputAsync(chatHistory);
          }
        ));

        DevConsole.AddCommand(Command.Create<string>(
          name: "stream",
          aliases: "s",
          helpText: "send message to chatgpt and stream response",
          p1: Parameter.Create(
            name: "message",
            helpText: "Message to display"
          ),
          callback: async (string message) => {
              chatHistory.AddUserMessage(message);
              await MessageOutputAsync(chatHistory);
              //string reply = await openAIChatCompletion.GenerateMessageAsync(chatHistory);
              //chatHistory.AddAssistantMessage(reply);
              //await MessageOutputAsync(chatHistory);
              await StreamMessageOutputAsync(openAIChatCompletion, chatHistory, AuthorRole.Assistant);
          }
        ));

        DevConsole.AddCommand(Command.Create(
          name: "save_history",
          aliases: "sh",
          helpText: "saves chat history",
          callback: () => {
              SerializeChatHistory();
          }
        ));

        openAIChatCompletion = new("gpt-3.5-turbo-0613", OpenAIKey.Key);
        chatHistory = openAIChatCompletion.CreateNewChat("You are a librarian, expert about books");

        DevConsole.OpenConsole();
    }

    private static async Task StreamMessageOutputAsync(IChatCompletion chatGPT, ChatHistory chatHistory, AuthorRole authorRole)
    {
        DevConsole.Log($"{authorRole}: ");
        string fullMessage = string.Empty;

        await foreach (string message in chatGPT.GenerateMessageStreamAsync(chatHistory))
        {
            fullMessage += message;
            DevConsole.Append(message);
// DevConsole.Log(message);
        }

        DevConsole.Log("\n------------------------");
        chatHistory.AddMessage(authorRole, fullMessage);
    }


    // Update is called once per frame
    void Update()
    {
        
    }

    private async Task OpenAIChatSampleAsync()
    {
        Console.WriteLine("======== Open AI - ChatGPT ========");

        OpenAIChatCompletion openAIChatCompletion = new("gpt-3.5-turbo-0613", "TODO");

        await StartChatAsync(openAIChatCompletion);
    }

    private async Task StartChatAsync(IChatCompletion chatGPT)
    {
        Console.WriteLine("Chat content:");
        Console.WriteLine("------------------------");

//        var chatHistory = chatGPT.CreateNewChat("You are a librarian, expert about books");

        // First user message
        chatHistory.AddUserMessage("Hi, I'm looking for book suggestions");
        await MessageOutputAsync(chatHistory);

        // First bot assistant message
        string reply = await chatGPT.GenerateMessageAsync(chatHistory);
        chatHistory.AddAssistantMessage(reply);
        await MessageOutputAsync(chatHistory);

        // Second user message
        chatHistory.AddUserMessage("I love history and philosophy, I'd like to learn something new about Greece, any suggestion");
        await MessageOutputAsync(chatHistory);

        // Second bot assistant message
        reply = await chatGPT.GenerateMessageAsync(chatHistory);
        chatHistory.AddAssistantMessage(reply);
        await MessageOutputAsync(chatHistory);
    }

    private static Task MessageOutputAsync(ChatHistory chatHistory)
    {
        var message = chatHistory.Messages.Last();

        //DevConsole.Log(message);
        DevConsole.Log($"{message.Role}: {message.Content}");
        DevConsole.Log("------------------------");

        return Task.CompletedTask;
    }

    private void SerializeChatHistory()
    {
        DevConsole.Log(JsonUtility.ToJson(SerializableChatHistory.FromChatHistory(chatHistory)));
    }
}
