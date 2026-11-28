import { useState } from 'react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'

type ConcurrencyConflictDialogProps = {
  open: boolean
  onKeepEditing: () => void
  onReload: () => Promise<void>
}

/** Shown on 412: the product or one of its variants changed after this form was loaded. */
export function ConcurrencyConflictDialog({ open, onKeepEditing, onReload }: ConcurrencyConflictDialogProps) {
  const [isReloading, setIsReloading] = useState(false)

  async function handleReload() {
    setIsReloading(true)
    await onReload()
    setIsReloading(false)
  }

  return (
    <Dialog open={open} onOpenChange={(isOpen) => !isOpen && onKeepEditing()}>
      <DialogContent showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>Someone else changed this product</DialogTitle>
          <DialogDescription>
            Reload latest? Your unsaved changes will be lost. You can keep editing to copy them first, but they cannot
            be saved until you reload.
          </DialogDescription>
        </DialogHeader>
        <DialogFooter>
          <Button variant="outline" onClick={onKeepEditing}>
            Keep editing
          </Button>
          <Button onClick={() => void handleReload()} disabled={isReloading}>
            Reload latest
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
