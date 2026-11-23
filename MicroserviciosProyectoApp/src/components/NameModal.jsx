import { useState } from 'react'
import { Alert, Button, Form, InputGroup, Modal } from 'react-bootstrap'
import { getErrorMessage } from '../api/client'

// Modal para pedir un nombre (crear directorio, renombrar archivo/directorio).
export default function NameModal({ title, label = 'Nombre', initial = '', suffix = '', onClose, onSubmit }) {
  const [name, setName] = useState(initial)
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  async function handleSubmit(e) {
    e.preventDefault()
    if (!name.trim()) {
      setError('El nombre es obligatorio.')
      return
    }
    setBusy(true)
    setError(null)
    try {
      await onSubmit(name.trim())
    } catch (err) {
      setError(getErrorMessage(err))
      setBusy(false)
    }
  }

  return (
    <Modal show onHide={onClose} centered>
      <Form onSubmit={handleSubmit}>
        <Modal.Header closeButton>
          <Modal.Title>{title}</Modal.Title>
        </Modal.Header>
        <Modal.Body>
          {error && <Alert variant="danger">{error}</Alert>}
          <Form.Group>
            <Form.Label>{label}</Form.Label>
            <InputGroup>
              <Form.Control autoFocus value={name} maxLength={200} onChange={(e) => setName(e.target.value)} />
              {suffix && <InputGroup.Text>{suffix}</InputGroup.Text>}
            </InputGroup>
          </Form.Group>
        </Modal.Body>
        <Modal.Footer>
          <Button variant="secondary" onClick={onClose} disabled={busy}>
            Cancelar
          </Button>
          <Button type="submit" disabled={busy}>
            Guardar
          </Button>
        </Modal.Footer>
      </Form>
    </Modal>
  )
}
