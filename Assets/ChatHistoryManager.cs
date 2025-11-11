using Microsoft.SemanticKernel.AI.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AI.OpenAI.ChatCompletion;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets
{
    internal class ChatHistoryManager
    {
        //TODO: support different personalities
        //TODO: support compaction - test now

        private object syncLock = new object();

        private const string ChatHistoryFileName = "chat_history.json";
        private const int CharactersPerToken = 4;

        // See https://platform.openai.com/docs/models/overview
        // gpt-3.5-turbo - 4097
        // gpt-3.5-turbo-16k - 16385
        // gpt-4 - 8192
        // gpt-4-32k - 32768
        private int MaxChatHistorySize = 4097;

        private int summarizeErrorCount = 0;

        private IChatCompletion openAIChatCompletion;

        public ChatHistoryManager(IChatCompletion openAIChatCompletion) 
        {
            this.openAIChatCompletion = openAIChatCompletion;
        }

        private bool ShouldCompactChatHistory(ChatHistory chatHistory)
        {
            return GetChatHistorySize(chatHistory) > MaxChatHistorySize - (MaxChatHistorySize / 10); // leaving 10% buffer
        }

        private int GetChatHistorySize(ChatHistory chatHistory)
        {
            int size = 0;
            foreach (var message in chatHistory)
            {
                size += GetChatMessageSize(message);
            }
            return size;
        }

        private int GetChatMessageSize(ChatMessageBase chatMessage)
        {
            return (chatMessage.Content.Length + chatMessage.Role.ToString().Length + 2) / CharactersPerToken;
        }

        public async Task CompactChatHistory(ChatHistory chatHistory)
        {
            if (!ShouldCompactChatHistory(chatHistory))
            {
                Debug.Log("Chat history is not too big, skipping compaction");
                return;
            }
            
            Debug.Log($"Compacting chat history, chat history size {GetChatHistorySize(chatHistory)}");
            // Remove 50% of the messages by length
            int i = 0;
            int size = 0;
            for(; i < chatHistory.Count; i++)
            {
                size += GetChatMessageSize(chatHistory[i]);
                if (size > MaxChatHistorySize / 2)
                {
                    break;
                }
            }

            Debug.Assert(chatHistory[0].Role == AuthorRole.System);
            List<ChatMessageBase> messagesToRemove =  chatHistory.GetRange(1, i);

            ChatHistory chatMessagesToSummarize = new ChatHistory();
            chatMessagesToSummarize.AddMessage(AuthorRole.System, 
                "Summarize following chat conversation between user and assistant:");
            foreach (var message in messagesToRemove)
            {
                chatMessagesToSummarize.AddMessage(message.Role, message.Content);
            }

            try
            {
                Debug.Log($"Calling API for compacting chat history for first {i} out of {chatHistory.Count} entries");
                Debug.Log(String.Join('\n', (Array)chatMessagesToSummarize.ToArray()));
                ChatRequestSettings chatRequestSettings = new ChatRequestSettings();
                chatRequestSettings.MaxTokens = 512;
                string summary = await openAIChatCompletion.GenerateMessageAsync(chatMessagesToSummarize, 
                    chatRequestSettings);
                Debug.Log("Compacting chat history response: " + summary);
                summarizeErrorCount = 0;
                chatHistory.RemoveRange(1, i);
                chatHistory.InsertMessage(1, AuthorRole.User, "Summary of previous conversation: " + summary);
            }
            catch (Exception e)
            {
                summarizeErrorCount++;
                Debug.LogError($"Failed to summarize chat history: {e.Message}");
                if (summarizeErrorCount > 5)
                {
                    Debug.LogError("Too many errors while summarizing chat history, disabling compaction");
                    chatHistory.RemoveRange(1, i);
                    summarizeErrorCount = 0;
                }
                return;
            }
        }

        public void SaveChatHistory(ChatHistory chatHistory)
        {
            SerializableChatHistory serializableChatHistory = 
                SerializableChatHistory.FromChatHistory(chatHistory);

            string fullPath = Path.Join(Application.persistentDataPath, ChatHistoryFileName);
            lock(syncLock)
            {
                File.WriteAllText(fullPath, JsonUtility.ToJson(serializableChatHistory));
            }
        }

        public ChatHistory LoadChatHistory()
        {
            if (!File.Exists(Path.Join(Application.persistentDataPath, ChatHistoryFileName)))
            {
                return openAIChatCompletion.CreateNewChat(new Assets.Personalities.Iva().ToString());
            }

            string fullPath = Path.Join(Application.persistentDataPath, ChatHistoryFileName);
            lock(syncLock)
            {
                string json = File.ReadAllText(fullPath);
                SerializableChatHistory serializableChatHistory = JsonUtility.FromJson<SerializableChatHistory>(json);
                return serializableChatHistory.ToChatHistory();
            }
        }    
    }
}
