# Game Dev MCP Plugin (`game-dev-mcp`)

Antigravity workspace plugin bundling **Context7 MCP** (up-to-date framework/engine documentation lookup) and **Godot MCP** (Godot 4 editor & project integration) for `thespieler11/let-them-eat`.

> **Cross-client support:** The same `mcpServers` entries are mirrored in the repository root [`.mcp.json`](../../../.mcp.json) for Cursor, Claude Code, and other MCP-compatible editors, and can also be placed globally in `~/.gemini/config/mcp_config.json`.

---

## Included MCP Servers

### 1. Context7 (`context7`)

Default configuration (Stdio via `npx`):

```json
{
  "mcpServers": {
    "context7": {
      "command": "npx",
      "args": ["-y", "@upstash/context7-mcp"]
    }
  }
}
```

#### Streamable HTTP & API Key (Optional)

Context7 also supports remote **Streamable HTTP** transport in Antigravity without needing a local Node/npx process:

```json
{
  "mcpServers": {
    "context7": {
      "url": "https://mcp.context7.com/mcp"
    }
  }
}
```

For higher rate limits or private repositories, you can provide an optional `CONTEXT7_API_KEY`:

- **Local Stdio:** add `"env": { "CONTEXT7_API_KEY": "<your-key>" }` (or pass `"--api-key", "<your-key>"` in `args`) in your **machine-local** `~/.gemini/config/mcp_config.json`.
- **Never commit API keys** to `.agents/plugins/game-dev-mcp/mcp_config.json` or `.mcp.json`.

---

### 2. Godot (`godot`)

Default configuration (Stdio via `npx`):

```json
{
  "mcpServers": {
    "godot": {
      "command": "npx",
      "args": ["-y", "@satelliteoflove/godot-mcp"]
    }
  }
}
```

#### Installing the Godot 4 Editor Addon

`@satelliteoflove/godot-mcp` communicates with a Godot 4 editor addon inside your Godot project. To install the addon into a Godot project directory, run:

```bash
npx @satelliteoflove/godot-mcp --install-addon <godot-project-path>
```

Then open the project in **Godot 4** and enable the plugin under **Project → Project Settings → Plugins**.

#### Popular Alternatives

If you prefer a different Godot MCP server or headless CLI workflow, you can swap the `godot` entry in `~/.gemini/config/mcp_config.json` (or locally):

- **`@npgamedev/godot-mcp-server`** (npm/npx):
  ```json
  "godot": {
    "command": "npx",
    "args": ["-y", "@npgamedev/godot-mcp-server"]
  }
  ```
- **`Coding-Solo/godot-mcp`** (local build using the `GODOT_PATH` environment variable):
  ```json
  "godot": {
    "command": "node",
    "args": ["/path/to/godot-mcp/build/index.js"],
    "env": {
      "GODOT_PATH": "/path/to/godot"
    }
  }
  ```

---

## Requirements & Managing the Plugin

- **Prerequisites:** Node.js (with `npx` on `PATH`) for Stdio servers.
- **Automatic Discovery:** Antigravity automatically discovers and enables `.agents/plugins/game-dev-mcp/` when this repository is opened.
- **Inspecting Active Servers:** In Antigravity, open **Additional Options (...) → MCP Servers** to verify `context7` and `godot` are connected.
- **Disabling Locally:** Disable via the Plugins settings UI, `agy plugin disable game-dev-mcp`, or in your personal `config.json`:
  ```json
  {
    "plugins": {
      "game-dev-mcp": { "enabled": false }
    }
  }
  ```
