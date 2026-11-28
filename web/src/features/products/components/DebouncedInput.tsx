import { useEffect, useState, type ComponentProps } from 'react'
import { Input } from '@/components/ui/input'

const DELAY_MS = 300

type DebouncedInputProps = Omit<ComponentProps<typeof Input>, 'value' | 'onChange'> & {
  value: string
  /** Called with the trimmed text 300 ms after the last keystroke. */
  onCommit: (value: string) => void
}

/** Text input that shows every keystroke at once but reports the value only after a pause in typing. */
export function DebouncedInput({ value, onCommit, ...props }: DebouncedInputProps) {
  const [text, setText] = useState(value)
  const [lastValue, setLastValue] = useState(value)
  const [lastSent, setLastSent] = useState(value)

  // The value changed outside this input (Back button, a link): show it. When it is just our own commit
  // coming back, keep the text, because the user may have typed more in the meantime.
  if (value !== lastValue) {
    setLastValue(value)
    if (value !== lastSent) {
      setText(value)
      setLastSent(value)
    }
  }

  useEffect(() => {
    const trimmed = text.trim()
    if (trimmed === value) {
      return
    }
    const timer = setTimeout(() => {
      setLastSent(trimmed)
      onCommit(trimmed)
    }, DELAY_MS)
    return () => clearTimeout(timer)
  }, [text, value, onCommit])

  return <Input {...props} value={text} onChange={(event) => setText(event.target.value)} />
}
