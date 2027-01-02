import { useEffect, useState } from 'react'

const messages: Record<string, string> = {
  Pending: 'We received your order.',
  StockReserved: 'Your products are reserved. We are processing your payment.',
  Confirmed: 'Your payment was successful. Thank you for your order!',
  Rejected: 'Sorry, we could not reserve your products.',
  Cancelled: 'Your payment failed, so we cancelled your order.',
}

const finalStatuses = ['Confirmed', 'Rejected', 'Cancelled']

interface OrderStatusProps {
  orderId: number
}

function OrderStatus({ orderId }: OrderStatusProps) {
  const [status, setStatus] = useState('Pending')

  useEffect(() => {
    async function loadStatus() {
      try {
        const response = await fetch(`/api/orders/${orderId}`)

        if (!response.ok) {
          return
        }

        const order = await response.json()
        setStatus(order.status)

        if (finalStatuses.includes(order.status)) {
          clearInterval(timer)
        }
      } catch {
        // No connection right now. We ask again in a second.
      }
    }

    const timer = setInterval(loadStatus, 1000)

    return () => clearInterval(timer)
  }, [orderId])

  return (
    <p className={`status ${status}`}>
      Order {orderId}: {messages[status]}
    </p>
  )
}

export default OrderStatus