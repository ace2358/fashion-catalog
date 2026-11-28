import { Button } from '@/components/ui/button'

type MessagePanelProps = {
  title: string
  detail: string
  action?: { label: string; onClick: () => void }
  /** Errors are announced to screen readers at once. */
  isError?: boolean
}

/** Takes the place of the table or form when there is nothing to show (empty, not found, error). */
export function MessagePanel({ title, detail, action, isError = false }: MessagePanelProps) {
  return (
    <div
      role={isError ? 'alert' : undefined}
      className="flex flex-col items-center gap-3 rounded-lg border px-6 py-16 text-center"
    >
      <h2 className="font-medium">{title}</h2>
      <p className="max-w-md text-sm text-muted-foreground">{detail}</p>
      {action && (
        <Button variant="outline" onClick={action.onClick}>
          {action.label}
        </Button>
      )}
    </div>
  )
}
