using Microsoft.SemanticKernel.AI.ChatCompletion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Assets
{
    [Serializable]
    public class SerializableChatMessage
    {
        /// <summary>
        /// Role of the author of the message
        /// </summary>
        public string Role;

        /// <summary>
        /// Content of the message
        /// </summary>
        public string Content;
    }
}
