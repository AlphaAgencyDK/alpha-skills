import { atom, read, update } from 'claude-code'
import type { EngineInterface, Register } from 'claude-code'

import type { Mark, MarkState } from '../types'

// The /mark skill (skills/mark) saves each mark as <dir>/<id>.json.
// This mod shows them in a pane; status lives in <dir>/status.json, written by
// the mark_status tool the orchestrator calls, so it survives reloads and resumes.

const PANE = 'mark-bugs'
const TITLE = 'Bug marks'

const dirAtom = atom({ plugin: 'mark', key: 'dir' } as const, '', { shape: 'dir-1' })
const marksAtom = atom({ plugin: 'mark', key: 'marks' } as const, [] as Mark[], {
  shape: 'marks-1',
})

const STATES: MarkState[] = ['queued', 'working', 'review', 'fixed', 'answered', 'needs-input', 'skipped']

const LABEL: Record<MarkState, string> = {
  'needs-input': 'NEEDS INPUT',
  working: 'WORKING',
  review: 'REVIEW',
  queued: 'QUEUED',
  fixed: 'FIXED',
  answered: 'ANSWERED',
  skipped: 'SKIPPED',
}

const COLOR: Record<MarkState, string> = {
  'needs-input': 'warning',
  working: 'claude',
  review: 'suggestion',
  queued: 'text',
  fixed: 'success',
  answered: 'success',
  skipped: 'inactive',
}

// Display order: what needs the user first, then work in flight, then done.
const ORDER: Record<MarkState, number> = {
  'needs-input': 0,
  working: 1,
  review: 2,
  queued: 3,
  fixed: 4,
  answered: 5,
  skipped: 6,
}

type StatusFile = Record<string, { state: MarkState; detail?: string }>

const padId = (id: string) => (/^\d+$/.test(id) ? id.padStart(3, '0') : id)
const join = (dir: string, name: string) => dir.replace(/[\\/]+$/, '') + '/' + name

async function readStatus($: EngineInterface, dir: string): Promise<StatusFile> {
  try {
    const parsed = JSON.parse(await $.fs.read(join(dir, 'status.json')))
    return parsed && typeof parsed === 'object' ? (parsed as StatusFile) : {}
  } catch {
    return {}
  }
}

async function refresh($: EngineInterface): Promise<void> {
  const dir = await read($, dirAtom)
  if (!dir) return
  let names: string[]
  try {
    const entries = await $.fs.list(dir)
    names = entries.filter(x => x.kind === 'file' && /^\d+\.json$/.test(x.name)).map(x => x.name)
  } catch {
    return
  }
  const old = await read($, marksAtom)
  const known = new Map(old.map(m => [m.id, m]))
  const status = await readStatus($, dir)
  const fresh: Mark[] = []
  for (const name of names.sort()) {
    const id = name.slice(0, -5)
    let base = known.get(id)
    if (!base) {
      try {
        const j = JSON.parse(await $.fs.read(join(dir, name)))
        base = {
          id,
          note: String(j.note ?? ''),
          window: String(j.window ?? ''),
          image: String(j.image ?? ''),
          created: String(j.created ?? ''),
          state: 'queued',
          detail: '',
        }
      } catch {
        continue // half-written; next tick
      }
    }
    const s = status[id]
    const state = s && STATES.includes(s.state) ? s.state : 'queued'
    fresh.push({ ...base, state, detail: s?.detail ?? '' })
  }
  if (JSON.stringify(fresh) !== JSON.stringify(old)) await update($, marksAtom, () => fresh)
}

function text(t: string) {
  // An MCP-style tool's result must be a string, an array of blocks, or undefined.
  return { result: t }
}

export const register: Register = on => {
  on('session.start', async ($, e, next) => {
    await $.command.register({
      name: 'mark-pane',
      description: 'Show the /mark bug list and fix status in a pane',
    })
    await $.tool.register({
      name: 'mark_session',
      description:
        'Point the Bug marks pane at a /mark session folder and open it. Call once when /mark starts (or resumes) with the session dir.',
      inputSchema: {
        type: 'object',
        properties: { dir: { type: 'string', description: 'Absolute path of the /mark session folder' } },
        required: ['dir'],
      },
      isDeferred: false,
    })
    await $.tool.register({
      name: 'mark_status',
      description:
        'Set the status of a /mark bug in the Bug marks pane: queued, working (fixer agent running), review (agent done, orchestrator reviewing/integrating), fixed, answered (a question mark, answered in the chat), needs-input (waiting on the user), skipped. detail = one short line (e.g. "agent on ProductList.tsx", "fixed in a1b2c3d", the question asked).',
      inputSchema: {
        type: 'object',
        properties: {
          id: { type: 'string', description: 'Mark id, e.g. "003" or "3"' },
          state: { type: 'string', enum: STATES },
          detail: { type: 'string' },
        },
        required: ['id', 'state'],
      },
      isDeferred: false,
    })
    $.clock.every(2000, () => refresh($))
    if (await read($, dirAtom)) void refresh($)

    return next(e)
  })

  on('command.run', { command: 'mark-pane' }, async $ => {
    await $.ui.open({ id: PANE, title: TITLE })
    const dir = await read($, dirAtom)
    return { text: dir ? `Bug marks pane opened (${dir}).` : 'Bug marks pane opened. Run /mark to start a session.' }
  })

  on('tool.run', { tool: 'mcp__mark__mark_session' }, async ($, e) => {
    const dir = String((e as unknown as { dir?: unknown }).dir ?? '').trim()
    if (!dir) return { deny: 'dir is required' }
    if ((await read($, dirAtom)) !== dir) {
      await update($, dirAtom, () => dir)
      await update($, marksAtom, () => [])
    }
    try {
      await refresh($)
      const { isPlaced } = await $.ui.open({ id: PANE, title: TITLE })
      return text(`Pane watching ${dir}${isPlaced ? '' : ' (no surface is drawing panes right now)'}.`)
    } catch (err) {
      return { deny: `Could not open the pane: ${String(err)}` }
    }
  })

  on('tool.run', { tool: 'mcp__mark__mark_status' }, async ($, e) => {
    const input = e as unknown as { id?: unknown; state?: unknown; detail?: unknown }
    const dir = await read($, dirAtom)
    if (!dir) return { deny: 'No /mark session: call mark_session first.' }
    const id = padId(String(input.id ?? '').trim())
    const state = String(input.state ?? '') as MarkState
    if (!id) return { deny: 'id is required' }
    if (!STATES.includes(state)) return { deny: `state must be one of ${STATES.join(', ')}` }
    try {
      const status = await readStatus($, dir)
      status[id] = { state, detail: typeof input.detail === 'string' ? input.detail : '' }
      await $.fs.write(join(dir, 'status.json'), JSON.stringify(status, null, 2))
      await refresh($)
      return text(`#${id} → ${state}`)
    } catch (err) {
      return { deny: `Could not write status.json: ${String(err)}` }
    }
  })

  on('ui.render', { component: 'Pane', requestId: PANE }, async ($, e) => {
    const { Box, Text, Button } = $.ui.resolve(e)
    const dir = await read($, dirAtom)
    const marks = [...(await read($, marksAtom))].sort(
      (a, b) => ORDER[a.state] - ORDER[b.state] || a.id.localeCompare(b.id),
    )
    const count = (s: MarkState) => marks.filter(m => m.state === s).length
    const open = marks.length - count('fixed') - count('answered') - count('skipped')
    const summary = `${open} open · ${count('working')} working · ${count('needs-input')} need input · ${count('fixed')} fixed${count('answered') ? ` · ${count('answered')} answered` : ''}`

    return (
      <Box flexDirection="column">
        <Text bold>{summary}</Text>
        {marks.length === 0 && (
          <Text dimColor>
            {dir ? 'No marks yet. Press Ctrl+Shift+B, box the bug, type a note, Enter.' : 'Run /mark to start a session.'}
          </Text>
        )}
        {marks.map(m => {
          const done = m.state === 'fixed' || m.state === 'answered' || m.state === 'skipped'
          return (
            <Box key={m.id} flexDirection="column" marginTop={1}>
              <Button
                key={'mark-' + m.id}
                label={`#${m.id} ${m.note || '(no note)'}`}
                onPress={() => {
                  if (m.image) void $.process.run(['explorer.exe', m.image]).catch(() => undefined)
                }}
              >
                <Text color={COLOR[m.state]} bold>
                  {LABEL[m.state]}
                </Text>
                <Text dimColor={done}>
                  {' '}#{m.id} {m.note || '(no note)'}
                </Text>
              </Button>
              {m.detail !== '' && <Text dimColor>{'   ' + m.detail}</Text>}
            </Box>
          )
        })}
        {marks.length > 0 && <Text dimColor>{'\n'}Press a row to open its screenshot.</Text>}
      </Box>
    )
  })
}
