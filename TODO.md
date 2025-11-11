# Assistant.ai

Worklog:

## Current TODOs

- Add avatar name and relationship to left top corner
- Change for avatar settings to be triggered by clicking on name
- Add name to avatar settings UI
- Add relationship to avatar settings UI

- Use some UI Framework ???
- Use better quality Avatars than ready player me by default ???

- [ ] Add ability to change Avatar
    - [ ] Just have 2 avatars to select from
	- [ ] Add ability to edit Avatar
- [ ] Integrate Avatar editor
- [x] Memory support
   - [x] Save and Load
   - [x] Compaction support
   - [ ] Add dates to conversation 
   - [ ] Test compaction
- [x] Proper Salsa integrtion of iOS
- [ ] Settings UI
	- [x] Settings UI button
	- [ ] Name
	- [x] Voice with test
	- [ ] Personality editor
		- [ ] Try out Assistant API for this
- [ ] Add ads
	- [ ] Test that ads working
- [ ] Select tier UI
  - [ ] Add UI to select OpenAI token for free tier
  - [ ] Add UI to upggrade to paid tier
  - [ ] Integrate with Ads to show for ads tier

## Bugs
- [ ] Record button is too sensitive

## Complete
- POC
	- [x] TTS - RTVoice
	- [x] SST 
		- [x] use Whisper
		- [x] Voice activity detection - hack Dissonance
	- [x] Chat UI
	- [x] Add ReadyPlayerMe avatar
	- [x] LipSync for avatar using Oculus LipSync
	- [x] Run on Android
- [x] Replace OpenAIApi integration for completion with one from Semantic Kernel
	- [x] Make sure it works with GPT4
	- [x] See if there is STT connector for Whisper - doesn't work with Whisper

## P0
- [x] Make Solution working on iOS
    - [x] Figure out how to debug iOS - there is a Unity bug
	- [x] Cleanup unused TTS/SST
- [x] Make LipSync working on iOS
    - [x] Try replacing Oculus LipSync with Salsa - at least demo works
    - [x] Figure out why Assistant doesn't work
	- [ ] Do proper integration with NativeSpeak for iOS
- [ ] TTS
	- [x] Hardcode default voices for at least one avatar
- [x] Fix listening delay on startup
	-  [ ] Try Recognissimo offline and online with Whisper
		- [x] Build prototype
		- [x] Fix to have proper transitions
		- [x] Refactor into standalone component
		- [x] See if I can use larger English model - not worth it
		- [x] Replace existing voice activation solution
		- [ ] See if I can safely use offline recognition if Whisper returns error
		- [x] Test on iOS
            - [x] Fix Recognissimo in iOS      
		- [ ] Remove old implementation
- [ ] Avatar changes
	- [x] Proper support for Avatar memory
	- [ ] Separate memory per each avatar
- [ ] UI changes
    - [x] Rounded corners
	- [x] Proper send/record components
	- [x] Voice conversation view
	    - [x] Chat messages to dissapear
	- [ ] Chat input field logic
	    - [x] Key down to interrupt and record message
		- [x] Cleanup current message if user starts typing
		- [x] Interrupt speech
		- [x] Change logic to only show one record or send button
		- [ ] Make input field larger and properly scale for different devices
		- [ ] Make sure that input field never goes out of screen
		- [ ] UI fixes to it never overlaps with input
		- [ ] Make text bubbles semi-transparent
		- [ ] Remove previous messages if output is too large
	- [ ] Chat view
    - [ ] Login experience for entering OpenAI key
	- [ ] Avatar selection UI
- [ ] Conversation bugs
	- [ ] Fix issue when reponse drops mid-sentence - experiment with temperature, or send follow up request
	- [ ] Fix when message appears twice
	- [ ] Properly support emojis
- [ ] Android
    - [x] Make sure screen is always on
    - [x] Don't start/stop recording engine, for some reason it is slow
    - [x] Check microphone capturing settings for recording sent to Whisper, probably settings are off
    - [x] Don't break into listening mode until avatar stopped speaking
	- [x] Figure out delay with last sentence and microphone recording
- [x] Repro for recorgnissimo crash
- [ ] Settings for different conversation modes
	- [ ] Turn off microphone
	- [ ] When user in headphones, listen all the time and allow interrupting avatar

## P1/P2
- [x] Integrate online TTS
	- [x] Integrate ElevenLabs - it is expensive
	- [x] Integrate with Azure TTS
	- [x] Integrate with OpenAI TTS
		- [ ] Explore if it is possible to limit request limit to use OpenAI TTS in free tier
- [ ] UI changes
	- [ ] Beautiful control elements
	- [ ] Different modes
		- [ ] Full Avatar
		- [ ] Avatar with Text
		- [ ] Full text
	- [ ] Add avatar to the room
	- [ ] Make ping/zoom working within the room
- [ ] Avatar changes
	- [x] Proper support for Avatar memory
	- [ ] Avatar animations based on emotions
	- [ ] Avatar selection UI
	- [ ] Avatar personalities
		- [ ] Generate Avatar personality based on book/facebook/etc.
	- [ ] Avatar creator
- [ ] Add upgrade experience to use my key
	- [ ] Figure out how much OpenAI services are going to cost
- [ ] Add ads
- [ ] Company name
- [ ] Figure out how to register LLC/Corp
- [ ] Experiment with finetuning models
- [ ] Experiment with actions
	- [ ] Helper on Windows
	- [ ] Read/summarize/discuss latest news
	- [ ] Read/summarize email
	- [ ] Read/summarize calendar
	- [ ] Access to Google Assistant/Alexa capabilities
- [ ] Consider changing to use offline Whisper model
