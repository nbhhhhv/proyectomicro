import { useState } from 'react'
import { Button, Modal } from 'react-bootstrap'

export default function ConfirmModal({ title, message, confirmText = 'Confirmar', onConfirm, onCancel }) {
  const [busy, setBusy] = useState(false)

  async function handleConfirm() {
    setBusy(true)
    try {
      await onConfirm()
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal show onHide={onCancel} centered>
      <Modal.Header closeButton>
        <Modal.Title>{title}</Modal.Title>
      </Modal.Header>
      <Modal.Body>{message}</Modal.Body>
      <Modal.Footer>
        <Button variant="secondary" onClick={onCancel} disabled={busy}>
          Cancelar
        </Button>
        <Button variant="danger" onClick={handleConfirm} disabled={busy}>
          {confirmText}
        </Button>
      </Modal.Footer>
    </Modal>
  )
}
