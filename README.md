# streaik-vercel

.NET contracts for the [Vercel AI SDK](https://ai-sdk.dev/) shapes. They cover UI messages, chat requests, tools and media requests. [streaik-gateway](https://github.com/Streaik/streaik-gateway) uses them for API Chat and the media endpoints.

## Example API Chat request

```json
{
  "model": "openai/gpt-5.4-mini",
  "messages": [{
    "id": "message-1",
    "role": "user",
    "parts": [{ "type": "text", "text": "Say hi" }]
  }]
}
```
