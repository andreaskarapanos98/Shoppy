import { useEffect, useState } from 'react'
import type { Product } from './Product'
import OrderStatus from './OrderStatus'

function App() {
  const [products, setProducts] = useState<Product[]>([])
  const [email, setEmail] = useState('')
  const [isOrdering, setIsOrdering] = useState(false)
  const [orderId, setOrderId] = useState<number | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    async function loadProducts() {
      try {
        const response = await fetch('/api/products')

        if (!response.ok) {
          throw new Error(`The server answered ${response.status}`)
        }

        setProducts(await response.json())
      } catch {
        setError('We could not load the products. Please try again later.')
      }
    }

    loadProducts()
  }, [])

    async function buy(product: Product) {
    setIsOrdering(true)
    setOrderId(null)
    setError('')

    try {
      const response = await fetch('/api/orders', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          customerEmail: email,
          items: [{ productId: product.id, quantity: 1 }],
        }),
      })

      if (response.status === 400) {
        setError('Please check your email address.')
        return
      }

      if (!response.ok) {
        throw new Error(`The server answered ${response.status}`)
      }

      const order = await response.json()
      setOrderId(order.id)
    } catch {
      setError('We could not place your order. Please try again later.')
    } finally {
      setIsOrdering(false)
    }
  }

  return (
    <main>
      <h1>Shoppy</h1>

      <label>
        Your email
        <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} />
      </label>

      {orderId && <OrderStatus key={orderId} orderId={orderId} />}

      {error && <p className="error">{error}</p>}

      <ul className="products">
        {products.map((product) => (
          <li key={product.id}>
            <h2>{product.name}</h2>
            <p>€{product.price.toFixed(2)}</p>
            <p>{product.stock} in stock</p>
            <button disabled={isOrdering} onClick={() => buy(product)}>
              Buy
            </button>
          </li>
        ))}
      </ul>
    </main>
  )
}

export default App