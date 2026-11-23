import { Form, Pagination } from 'react-bootstrap'

export default function Pager({ page, pageSize, total, onPage, onPageSize }) {
  const pages = Math.max(1, Math.ceil(total / pageSize))
  const start = Math.max(1, Math.min(page - 2, pages - 4))
  const end = Math.min(pages, start + 4)
  const numbers = []
  for (let i = start; i <= end; i++) numbers.push(i)

  return (
    <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mt-3">
      <div className="d-flex align-items-center gap-2">
        <Form.Select
          size="sm"
          style={{ width: 'auto' }}
          value={pageSize}
          onChange={(e) => onPageSize(Number(e.target.value))}
          aria-label="Tamaño de página"
        >
          {[5, 10, 20, 50].map((n) => (
            <option key={n} value={n}>
              {n} por página
            </option>
          ))}
        </Form.Select>
        <small className="text-muted">{total} resultado(s)</small>
      </div>

      <Pagination className="mb-0">
        <Pagination.First disabled={page <= 1} onClick={() => onPage(1)} />
        <Pagination.Prev disabled={page <= 1} onClick={() => onPage(page - 1)} />
        {numbers.map((n) => (
          <Pagination.Item key={n} active={n === page} onClick={() => onPage(n)}>
            {n}
          </Pagination.Item>
        ))}
        <Pagination.Next disabled={page >= pages} onClick={() => onPage(page + 1)} />
        <Pagination.Last disabled={page >= pages} onClick={() => onPage(pages)} />
      </Pagination>
    </div>
  )
}
