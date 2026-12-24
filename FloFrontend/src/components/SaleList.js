import React, { useState, useEffect } from 'react';
import axios from 'axios';
import { API_BASE_URL } from '../config/api';
import '../styles/components/SaleList.css'; // Yeni CSS dosyasını dahil ediyoruz

const capitalize = (str) => {
  if (!str) return '';
  return str.split(' ')
            .map(word => word.charAt(0).toUpperCase() + word.slice(1))
            .join(' ');
};

const SaleList = ({ onUpdate }) => { // onUpdate prop'u eklendi
  const [sales, setSales] = useState([]);
  const [searchTerm, setSearchTerm] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  const fetchSales = async () => {
    try {
      const res = await axios.get(API_BASE_URL + '/sales');
      setSales(res.data);
      setLoading(false);
    } catch (err) {
      console.error('Satışlar alınamadı:', err);
      setError('Satışlar yüklenirken bir sorun oluştu.');
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchSales();
  }, [onUpdate]); // onUpdate prop'u değiştiğinde listeyi yenile

  if (loading) {
    return <div className="info-message">Yükleniyor...</div>;
  }

  if (error) {
    return <div className="error-message">{error}</div>;
  }

  if (sales.length === 0) {
    return <div className="info-message">Henüz hiç satış yapılmamış.</div>;
  }

  const visibleSales = [...sales].reverse().filter(s =>
    [s.name, s.brand, s.category, s.size]
      .some(value => String(value).toLowerCase().includes(searchTerm.toLowerCase()))
  );

  return (
    <section className="sale-list-container">
      <div className="list-heading">
        <div>
          <span className="editor-eyebrow">İşlem geçmişi</span>
          <h3 className="list-title">Yapılan satışlar</h3>
        </div>
        <span className="record-count">{sales.length} kayıt</span>
      </div>
      <div className="table-tools">
        <input
          type="search"
          value={searchTerm}
          onChange={event => setSearchTerm(event.target.value)}
          placeholder="Satış kaydı ara..."
          aria-label="Satış ara"
        />
      </div>
      <div className="table-scroll">
        <table className="sale-table">
        <thead>
          <tr>
            <th>Tarih</th>
            <th>Ürün Adı</th>
            <th>Marka</th>
            <th>Kategori</th>
            <th>Beden</th>
            <th>Miktar</th>
          </tr>
        </thead>
        <tbody>
          {visibleSales.map(s => (
            <tr key={s.id}>
              <td>{new Date(s.date).toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })}</td>
              <td><strong>{capitalize(s.name)}</strong></td>
              <td>{capitalize(s.brand)}</td>
              <td>{capitalize(s.category)}</td>
              <td>{s.size}</td>
              <td><span className="quantity-badge">{s.quantity}</span></td>
            </tr>
          ))}
        </tbody>
        </table>
        {visibleSales.length === 0 && <div className="table-empty">Arama sonucu bulunamadı.</div>}
      </div>
    </section>
  );
};

export default SaleList;