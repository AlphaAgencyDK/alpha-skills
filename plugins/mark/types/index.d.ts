export type MarkState = 'queued' | 'working' | 'review' | 'fixed' | 'answered' | 'needs-input' | 'skipped'

export type Mark = {
  id: string
  note: string
  window: string
  image: string
  created: string
  state: MarkState
  detail: string
}

declare module 'claude-code' {
  interface PluginState {
    'mark': {
      dir: Shaped<string>
      marks: Shaped<Mark[]>
    }
  }
}
