# MafPlayground.AI.Samples

Project-specific MAF examples and domain adapters. `BasicAgentEntity` implements
the reusable typed entity contract with optional persisted conversation sessions.
`TranslationWorkflowEntity` wraps the existing native typed workflow, preserving
parallel fan-out/fan-in, deterministic validation, and bounded semantic retry.

`AddMafPlaygroundSampleEntities` registers all four typed examples: Basic,
Basic RAG, host Help, and Translation. RAG and Help expose `{ "message": "..." }`
request schemas and `{ "text": "..." }` responses in the typed entity registry.
Interactive CLI and native DevUI agent input remains conversational text; the TUI
and `inspect` use the registered `{ "message": "..." }` contract.

Profile factories construct fresh agents, retrieval context, repair clients and
translation services through neutral Runtime factories. RAG/Help repairs and
translation validation use the run's selected chat model. Knowledge-base and
embedding configuration remain independently owned by Retrieval. The host must
register knowledge search; Help additionally requires its own `HelpAgentDefinition`
and `IHelpCapabilityCatalog`. Readiness callbacks report missing host dependencies
without constructing agents or calling models. Repository-specific Help
instructions and the command catalog remain in the CLI.

Sample registration is the only composition path: it installs options, default
native sources, and profile factories without a global chat client. Default
sources (`IBasicAgentSource`, `IBasicRagAgentSource`, `IHelpAgentSource`,
`ITranslationWorkflowSource`) build lazily with the runtime options resolved for
their entity ID and dispose the clients they own with the host. Profile factories
build the same agents with a bound execution profile. Hosts register the Help
definition with `AddHelpAgentDefinition`.
The ASP.NET example explicitly registers only Basic and Translation. Typed profile
runs use scope-owned clients and fresh native workflow executors. Translation
registers its own classifier for accepted, partially rejected, and fully rejected
branch results.
