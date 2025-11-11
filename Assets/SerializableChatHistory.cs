using Microsoft.SemanticKernel.AI.ChatCompletion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.VisualScripting;

namespace Assets
{
    [Serializable]
    public class SerializableChatHistory
    {
        public List<SerializableChatMessage> Messages;

        public ChatHistory ToChatHistory()
        {
            ChatHistory chatHistory = new ChatHistory();
            foreach (var message in Messages)
            {
                chatHistory.AddMessage(new AuthorRole(message.Role), message.Content);
            }
            return chatHistory;
        }

        public static SerializableChatHistory FromChatHistory(ChatHistory chatHistory)
        {
            SerializableChatHistory serializableChatHistory = new SerializableChatHistory();
            serializableChatHistory.Messages = new List<SerializableChatMessage>();
            foreach (var message in chatHistory)
            {
                serializableChatHistory.Messages.Add(new SerializableChatMessage() 
                { Role = message.Role.Label, Content = message.Content }); 
            }
            return serializableChatHistory;
        }
    }
}
