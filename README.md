# Human.ai

Experimental human like virtual assistant.

A real-time conversational AI system featuring lifelike avatars with synchronized speech, lip movements, and natural interactions.

## Overview
Virtual Human is an interactive avatar system that combines text-to-speech (TTS), lip-sync animation, and conversational AI to create realistic digital human interactions. Perfect for customer service, virtual assistants, education, entertainment, and accessibility applications.

## Demo

<p align="center">
<img src="screenshot.png" alt="drawing" style="height:600px;al"/>
</p>

## Core Capabilities

- **Real-time Conversation:** Natural language processing for fluid, context-aware dialogue using OpenAI models
- **3D Avatar Rendering:** Customizable virtual human characters with realistic expressions using Ready Player Me
- **Lip Sync Animation:** Accurate mouth movements synchronized with speech audio using SALSA LipSync Suite 
- **Hybrid Speech-to-Text (STT):** First voice it transcribed using lightweight Recognissimo model that also served as a reliable Voice Activity Detection (VAD). Then same audio clip is sent to OpenAI audio transcription API for high quality recogission.
- **Text-to-Speech (TTS):** High-quality voice synthesis with multiple voice options using RTVoice (with custom Eleven labs provider)
- **Full emoji support** ❤️

## Paid components

For obvious reasons paid components are not included
- [SALSA LipSync Suite](https://assetstore.unity.com/packages/tools/animation/salsa-lipsync-suite-148442)
- [RTVoice](https://assetstore.unity.com/packages/tools/audio/rt-voice-pro-41068)
- [Recognissimo](https://assetstore.unity.com/packages/tools/audio/recognissimo-offline-speech-recognition-203101)

## Getting started

- Purchase and install paid components to the default location
- Set API key in Assets\OpenAIKey.cs
- Open Assets\Scenes\Assistant.speech.unity