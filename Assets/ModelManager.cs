using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Crosstales.RTVoice.Model;
using Crosstales.RTVoice;
using System.Globalization;
using Microsoft.SemanticKernel.AI.ChatCompletion;
using Assets.Personalities;
using Microsoft.SemanticKernel.Connectors.AI.OpenAI.ChatCompletion;

internal class ModelManager
{
    private static object _lock = new object();
    private static IChatCompletion _chatCompletion;
    public static IChatCompletion ChatCompletion
    {
        get
        {
            if (_chatCompletion == null)
            {
                lock (_lock)
                {
                    if (_chatCompletion == null)
                    {
                        //_chatCompletion = new OpenAIChatCompletion("gpt-3.5-turbo-0613", OpenAIKey.Key);
                        //_chatCompletion = new OpenAIChatCompletion("gpt-4", OpenAIKey.Key);
                        // https://platform.openai.com/docs/models/gpt-4-and-gpt-4-turbo
                        _chatCompletion = new OpenAIChatCompletion("gpt-4", OpenAIKey.Key);
                    }
                }
            }

            return _chatCompletion;
        }
    }
}