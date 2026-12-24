import React, { useEffect, useState } from 'react';
import axios from 'axios';
import { API_BASE_URL } from '../config/api';
import '../styles/components/ProductList.css';

// Metinleri düzgün hale getiren yardımcı fonksiyon
const capitalize = (str) => {
  if (!str) return '';
  return str.split(' ')
            .map(word => word.charAt(0).toUpperCase() + word.slice(1))
            .join(' ');
};

const ProductList = ({ onUpdate }) => {
  const [products, setProducts] = useState([]);
  const [searchTerm, setSearchTerm] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  const fetchProducts = async () => {
    try {
      const res = await axios.get(API_BASE_URL + '/products');
      setProducts(res.data);
      setLoading(false);
    } catch (err) {
      console.error('Ürünler alınamadı:', err);
      setError('Ürünler yüklenirken bir sorun oluştu.');
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchProducts();
  }, [onUpdate]);

  const handleDelete = async (id) => {
    if (window.confirm('Bu ürünü silmek istediğinizden emin misiniz?')) {
      try {
        await axios.delete(`${API_BASE_URL}/products/${id}`);
        // Ürün silindikten sonra listeyi otomatik olarak güncelle
        fetchProducts(); 
      } catch (err) {
        console.error('Ürün silinemedi:', err);
        alert('Ürün silinemedi! Lütfen konsolu kontrol edin.');
      }
    }
  };

  if (loading) {
    return <div className="info-message">Yükleniyor...</div>;
  }

  if (error) {
    return <div className="error-message">{error}</div>;
  }

  if (products.length === 0) {
    return <div className="info-message">Henüz hiç ürün eklenmemiş.</div>;
  }

  const visibleProducts = products.filter(p =>
    [p.name, p.brand, p.category, p.size]
      .some(value => String(value).toLowerCase().includes(searchTerm.toLowerCase()))
  );

  return (
    <section className="product-list-container">
      <div className="list-heading">
        <div>
          <span className="editor-eyebrow">Envanter</span>
          <h3 className="list-title">Mevcut ürünler</h3>
        </div>
        <span className="record-count">{products.length} kayıt</span>
      </div>
      <div className="table-tools">
        <input
          type="search"
          value={searchTerm}
          onChange={event => setSearchTerm(event.target.value)}
          placeholder="Ürün, marka veya kategori ara..."
          aria-label="Ürün ara"
        />
      </div>
      <div className="table-scroll">
        <table className="product-table">
        <thead>
          <tr>
            <th>Ürün</th>
            <th>Marka</th>
            <th>Kategori</th>
            <th>Beden</th>
            <th>Fiyat</th>
            <th>Stok</th>
            <th>Eylemler</th>
          </tr>
        </thead>
        <tbody>
          {visibleProducts.map(p => (
            <tr key={p.id}>
              <td><strong>{capitalize(p.name)}</strong></td>
              <td>{capitalize(p.brand)}</td>
              <td>{capitalize(p.category)}</td>
              <td>{p.size}</td>
              <td>{Number(p.price).toLocaleString('tr-TR')} ₺</td>
              <td><span className={p.stock <= 5 ? 'stock-badge low' : 'stock-badge'}>{p.stock}</span></td>
              <td className="table-action">
                <button 
                  className="delete-button" 
                  onClick={() => handleDelete(p.id)}
                >
                  Sil
                </button>
              </td>
            </tr>
          ))}
        </tbody>
        </table>
        {visibleProducts.length === 0 && <div className="table-empty">Arama sonucu bulunamadı.</div>}
      </div>
    </section>
  );
};

export default ProductList;