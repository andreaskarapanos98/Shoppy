import { useEffect, useState } from 'react'
import type { Product } from './Product'

function App() {
  const [products, setProducts] = useState<Product[]>([])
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

  return (
    <main>
      <h1>Shoppy</h1>

      {error && <p className="error">{error}</p>}

      <ul className="products">
        {products.map((product) => (
          <li key={product.id}>
            <h2>{product.name}</h2>
            <p>€{product.price.toFixed(2)}</p>
            <p>{product.stock} in stock</p>
          </li>
        ))}
      </ul>
    </main>
  )
}

export default App