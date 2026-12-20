FREENDAER

<p align="center">
  <img src="images/readme.png" alt="FREENDAER - Intelligence Without Limits" width="100%">
</p><h3 align="center">Intelligence Without Limits.</h3><p align="center">
  An AI-powered desktop agent for Windows.
</p>---

FREENDAER is an AI-powered desktop agent for Windows, designed to bring intelligent assistance and computer interaction into one unified experience.

Use your preferred AI provider and let FREENDAER help you understand your screen, interact with applications, automate tasks, and work more efficiently.

«Your computer. Your AI. Your control.»

Vision

We believe AI should do more than generate text.

FREENDAER aims to make AI a practical desktop companion that can understand what's happening on your computer and help you take action.

Our goal is to build a flexible, provider-independent AI agent that puts users in control.

Planned Features

- Multi-AI Support — OpenAI, Claude, Gemini, and OpenRouter.
- Screen Understanding — Interpret what's visible on your screen.
- Voice Interaction — Communicate naturally using voice commands.
- Computer Control — Interact with applications using mouse and keyboard.
- Task Automation — Assist with repetitive desktop workflows.
- User Control — Review and interrupt actions whenever needed.
- Secure API Key Storage — Protect provider credentials locally.

Features are planned and will be implemented progressively.

Supported AI Providers

Provider | Status
OpenAI | Chat client implemented
Anthropic Claude | Chat client implemented
Google Gemini | Chat client implemented
OpenRouter | Chat client implemented

All providers will use a shared agent engine. The selected provider should not limit FREENDAER's core capabilities.

Technology

The initial architecture is planned around:

- C#
- .NET 10
- WPF (Windows Presentation Foundation)
- Windows APIs
- SQLite (planned)

Technology choices may evolve during development.

Privacy & Security

Security and user control are core design principles.

- API keys should be stored securely on the user's device.
- Sensitive actions should require user confirmation.
- Users should be able to stop ongoing operations.
- Agent actions should be transparent.

Project Roadmap

- [x] Project foundation
- [x] Initial WPF desktop interface
- [x] AI provider configuration and encrypted local key storage
- [x] Initial chat integration for OpenAI, Claude, Gemini, and OpenRouter
- [ ] Model discovery, connection testing, and streaming responses
- [x] Permission-based launcher for Notepad, Calculator, Paint, and File Explorer
- [x] Local tool permissions with confirmation before launching an application
- [ ] Shared AI tool-calling engine for desktop actions
- [ ] Screen understanding
- [ ] Mouse and keyboard control
- [ ] Voice interaction
- [ ] Task automation
- [ ] Security and testing
- [ ] Windows application release

Contributing

We welcome developers, designers, testers, and AI enthusiasts who want to help shape the future of desktop AI agents.

Contributions, ideas, and feedback are welcome.

License

License information will be added before the first public release.

---

<p align="center">
  <strong>FREENDAER</strong><br>
  Intelligence Without Limits.
</p>
