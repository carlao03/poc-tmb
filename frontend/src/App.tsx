import { useCallback, useEffect, useState, type FormEvent } from 'react'

const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:8080'

type OrderStatus = 'Pending' | 'Processing' | 'Completed'

type OrderSummary = {
  id: string
  clientName: string
  product: string
  amount: number
  status: OrderStatus
  createdAt: string
  updatedAt: string | null
}

type OrderStatusHistory = {
  status: OrderStatus
  changedAt: string
  notes?: string | null
}

type OrderDetails = OrderSummary & {
  history: OrderStatusHistory[]
}

type ApiOrderSummary = Omit<OrderSummary, 'status'> & {
  status: number
}

type ApiOrderStatusHistory = Omit<OrderStatusHistory, 'status'> & {
  status: number
}

type ApiOrderDetails = Omit<OrderDetails, 'status' | 'history'> & {
  status: number
  history: ApiOrderStatusHistory[]
}

type CreateOrderPayload = {
  clientName: string
  product: string
  amount: number
}

const statusStyles: Record<OrderStatus, string> = {
  Pending: 'bg-amber-100 text-amber-800',
  Processing: 'bg-sky-100 text-sky-800',
  Completed: 'bg-emerald-100 text-emerald-800',
}

const statusLabels: Record<OrderStatus, string> = {
  Pending: 'Pendente',
  Processing: 'Processando',
  Completed: 'Finalizado',
}

const normalizeStatus = (status: number): OrderStatus => {
  switch (status) {
    case 1:
      return 'Processing'
    case 2:
      return 'Completed'
    default:
      return 'Pending'
  }
}

const normalizeOrderSummary = (order: ApiOrderSummary): OrderSummary => ({
  ...order,
  status: normalizeStatus(order.status),
})

const normalizeOrderDetails = (order: ApiOrderDetails): OrderDetails => ({
  ...order,
  status: normalizeStatus(order.status),
  history: order.history.map((item) => ({
    ...item,
    status: normalizeStatus(item.status),
  })),
})

function App() {
  const [orders, setOrders] = useState<OrderSummary[]>([])
  const [selectedOrder, setSelectedOrder] = useState<OrderDetails | null>(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [creating, setCreating] = useState(false)

  const loadOrders = useCallback(async () => {
    setLoading(true)
    setError(null)
    try {
      const response = await fetch(`${API_URL}/orders`)
      if (!response.ok) {
        throw new Error('Não foi possível carregar os pedidos.')
      }
      const data: ApiOrderSummary[] = await response.json()
      setOrders(data.map(normalizeOrderSummary))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro inesperado.')
    } finally {
      setLoading(false)
    }
  }, [])

  const handleSelectOrder = useCallback(async (orderId: string) => {
    setError(null)
    try {
      const response = await fetch(`${API_URL}/orders/${orderId}`)
      if (!response.ok) {
        throw new Error('Não foi possível carregar os detalhes do pedido.')
      }
      const data: ApiOrderDetails = await response.json()
      setSelectedOrder(normalizeOrderDetails(data))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro inesperado.')
    }
  }, [])

  const handleCreateOrder = useCallback(
    async (payload: CreateOrderPayload, reset: () => void) => {
      setCreating(true)
      setError(null)
      try {
        const response = await fetch(`${API_URL}/orders`, {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
          },
          body: JSON.stringify(payload),
        })

    if (response.status === 400 || response.status === 422) {
          const problem = await response.json()
          throw new Error(Object.values(problem.errors ?? {}).flat().join(', '))
        }

        if (!response.ok) {
          throw new Error('Não foi possível criar o pedido.')
        }

        reset()
        await loadOrders()
      } catch (err) {
        setError(err instanceof Error ? err.message : 'Erro inesperado.')
      } finally {
        setCreating(false)
      }
    },
    [loadOrders]
  )

  useEffect(() => {
    loadOrders()
  }, [loadOrders])

  return (
    <div className="mx-auto flex min-h-screen max-w-6xl flex-col gap-6 px-4 py-8">
      <header className="flex flex-col gap-2 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <h1 className="text-3xl font-semibold text-slate-900">Pedidos</h1>
          <p className="text-sm text-slate-500">
            Crie pedidos e acompanhe o status de processamento em tempo real.
          </p>
        </div>
        <button
          onClick={loadOrders}
          className="inline-flex items-center justify-center rounded-md border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 shadow-sm transition hover:bg-slate-50 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2"
          disabled={loading}
        >
          {loading ? 'Atualizando...' : 'Atualizar lista'}
        </button>
      </header>

      <main className="grid gap-6 lg:grid-cols-[2fr,1fr]">
        <section className="rounded-lg border border-slate-200 bg-white shadow-sm">
          <div className="border-b border-slate-200 px-6 py-4">
            <h2 className="text-lg font-medium text-slate-800">Pedidos recentes</h2>
          </div>
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-slate-200">
              <thead className="bg-slate-50">
                <tr>
                  <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">
                    Cliente
                  </th>
                  <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">
                    Produto
                  </th>
                  <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">
                    Valor
                  </th>
                  <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">
                    Status
                  </th>
                  <th className="px-6 py-3 text-right text-xs font-medium uppercase tracking-wider text-slate-500">
                    Ações
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {orders.map((order) => (
                  <tr key={order.id} className="hover:bg-slate-50">
                    <td className="px-6 py-4 text-sm text-slate-700">{order.clientName}</td>
                    <td className="px-6 py-4 text-sm text-slate-500">{order.product}</td>
                    <td className="px-6 py-4 text-sm font-medium text-slate-700">
                      {order.amount.toLocaleString('pt-BR', {
                        style: 'currency',
                        currency: 'BRL',
                      })}
                    </td>
                    <td className="px-6 py-4">
                      <span
                        className={`inline-flex rounded-full px-3 py-1 text-xs font-medium ${statusStyles[order.status]}`}
                      >
                        {statusLabels[order.status]}
                      </span>
                    </td>
                    <td className="px-6 py-4 text-right">
                      <button
                        onClick={() => handleSelectOrder(order.id)}
                        className="text-sm font-medium text-indigo-600 hover:text-indigo-500"
                      >
                        Ver detalhes
                      </button>
                    </td>
                  </tr>
                ))}
                {orders.length === 0 && !loading && (
                  <tr>
                    <td className="px-6 py-8 text-center text-sm text-slate-500" colSpan={5}>
                      Nenhum pedido cadastrado ainda.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
          {error && (
            <div className="border-t border-rose-100 bg-rose-50 px-6 py-3 text-sm text-rose-700">
              {error}
            </div>
          )}
        </section>

        <aside className="flex flex-col gap-6">
          <CreateOrderCard creating={creating} onCreate={handleCreateOrder} />
          <OrderDetailsCard order={selectedOrder} />
        </aside>
      </main>
    </div>
  )
}

type CreateOrderCardProps = {
  creating: boolean
  onCreate: (payload: CreateOrderPayload, reset: () => void) => Promise<void>
}

function CreateOrderCard({ creating, onCreate }: CreateOrderCardProps) {
  const [clientName, setClientName] = useState('')
  const [product, setProduct] = useState('')
  const [amount, setAmount] = useState('')

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const parsedAmount = Number(amount)
    if (!Number.isFinite(parsedAmount) || parsedAmount <= 0) {
      alert('Informe um valor válido.')
      return
    }

    await onCreate(
      {
        clientName,
        product,
        amount: parsedAmount,
      },
      () => {
        setClientName('')
        setProduct('')
        setAmount('')
      }
    )
  }

  return (
    <section className="rounded-lg border border-slate-200 bg-white shadow-sm">
      <div className="border-b border-slate-200 px-6 py-4">
        <h2 className="text-lg font-medium text-slate-800">Novo pedido</h2>
      </div>
      <form onSubmit={handleSubmit} className="space-y-4 px-6 py-4">
        <div className="space-y-1">
          <label htmlFor="client" className="text-sm font-medium text-slate-700">
            Cliente
          </label>
          <input
            id="client"
            value={clientName}
            onChange={(event) => setClientName(event.target.value)}
            placeholder="Nome do cliente"
            className="w-full rounded-md border border-slate-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
            required
            maxLength={120}
          />
        </div>
        <div className="space-y-1">
          <label htmlFor="product" className="text-sm font-medium text-slate-700">
            Produto
          </label>
          <input
            id="product"
            value={product}
            onChange={(event) => setProduct(event.target.value)}
            placeholder="Produto solicitado"
            className="w-full rounded-md border border-slate-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
            required
            maxLength={200}
          />
        </div>
        <div className="space-y-1">
          <label htmlFor="amount" className="text-sm font-medium text-slate-700">
            Valor (R$)
          </label>
          <input
            id="amount"
            type="number"
            step="0.01"
            min="0.01"
            value={amount}
            onChange={(event) => setAmount(event.target.value)}
            placeholder="0,00"
            className="w-full rounded-md border border-slate-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
            required
          />
        </div>
        <button
          type="submit"
          className="w-full rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white shadow-sm transition hover:bg-indigo-500 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2"
          disabled={creating}
        >
          {creating ? 'Criando...' : 'Criar pedido'}
        </button>
      </form>
    </section>
  )
}

type OrderDetailsCardProps = {
  order: OrderDetails | null
}

function OrderDetailsCard({ order }: OrderDetailsCardProps) {
  if (!order) {
    return (
      <section className="rounded-lg border border-dashed border-slate-200 bg-white p-6 text-sm text-slate-500 shadow-sm">
        Selecione um pedido para visualizar os detalhes e o histórico de status.
      </section>
    )
  }

  return (
    <section className="rounded-lg border border-slate-200 bg-white shadow-sm">
      <div className="border-b border-slate-200 px-6 py-4">
        <div className="flex flex-col gap-1">
          <h2 className="text-lg font-medium text-slate-800">Detalhes do pedido</h2>
          <span className="text-xs text-slate-500">#{order.id}</span>
        </div>
      </div>
      <div className="space-y-4 px-6 py-4 text-sm text-slate-600">
        <div>
          <span className="block text-xs font-medium uppercase tracking-wide text-slate-500">
            Cliente
          </span>
          <span className="text-base text-slate-800">{order.clientName}</span>
        </div>
        <div>
          <span className="block text-xs font-medium uppercase tracking-wide text-slate-500">
            Produto
          </span>
          <span className="text-base text-slate-800">{order.product}</span>
        </div>
        <div className="grid grid-cols-2 gap-3">
          <div>
            <span className="block text-xs font-medium uppercase tracking-wide text-slate-500">
              Valor
            </span>
            <span className="text-base text-slate-800">
              {order.amount.toLocaleString('pt-BR', {
                style: 'currency',
                currency: 'BRL',
              })}
            </span>
          </div>
          <div>
            <span className="block text-xs font-medium uppercase tracking-wide text-slate-500">
              Status
            </span>
            <span className={`inline-flex rounded-full px-3 py-1 text-xs font-medium ${statusStyles[order.status]}`}>
              {statusLabels[order.status]}
            </span>
          </div>
        </div>
        <div>
          <span className="block text-xs font-medium uppercase tracking-wide text-slate-500">
            Histórico de status
          </span>
          <ul className="mt-2 space-y-2">
            {order.history.map((item) => (
              <li key={`${item.status}-${item.changedAt}`} className="flex items-start gap-3 rounded-md bg-slate-50 px-3 py-2">
                <span className={`mt-0.5 inline-flex h-6 min-w-[6rem] items-center justify-center rounded-full px-2 text-xs font-medium ${statusStyles[item.status]}`}>
                  {statusLabels[item.status]}
                </span>
                <div className="flex-1">
                  <p className="text-xs text-slate-500">
                    {new Date(item.changedAt).toLocaleString('pt-BR')}
                  </p>
                  {item.notes && <p className="text-sm text-slate-700">{item.notes}</p>}
                </div>
              </li>
            ))}
          </ul>
        </div>
      </div>
    </section>
  )
}

export default App
