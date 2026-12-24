import React, { useState, useEffect } from 'react';
import axios from 'axios';
import { API_BASE_URL } from '../config/api';
import '../styles/components/AddProduct.css';

const capitalize = (str) => {
  if (!str) return '';
  return str.split(' ')
            .map(word => word.charAt(0).toUpperCase() + word.slice(1))
            .join(' ');
};

const AddProduct = ({ onProductAdded }) => {
  const [product, setProduct] = useState({
    name: '',
    brand: '',
    size: '',
    price: '',
    category: '',
    stock: ''
  });
  const [brands, setBrands] = useState([]);
  const [categories, setCategories] = useState([]);

  // Bu iki değişken geri geldi
  const [successMessage, setSuccessMessage] = useState('');
  const [errorMessage, setErrorMessage] = useState('');

  const [loading, setLoading] = useState(false);

  useEffect(() => {
    axios.get(API_BASE_URL + '/products')
      .then(res => {
        const uniqueBrands = [...new Set(res.data.map(p => p.brand))];
        const uniqueCategories = [...new Set(res.data.map(p => p.category))];
        setBrands(uniqueBrands);
        setCategories(uniqueCategories);
      })
      .catch(err => console.error(err));
  }, []);

  const handleChange = (e) => {
    const { name, value } = e.target;
    setProduct(prevState => ({
      ...prevState,
      [name]: value
    }));
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setLoading(true);
    setSuccessMessage('');
    setErrorMessage('');

    if (!product.name || !product.brand || !product.category || !product.size || !product.price || !product.stock) {
      setErrorMessage('Lütfen tüm alanları doldurun.');
      setLoading(false);
      return;
    }

    try {
      const formattedProduct = {
        ...product,
        name: product.name.trim().toLowerCase(),
        brand: product.brand.trim().toLowerCase(),
        category: product.category.trim().toLowerCase(),
        price: parseFloat(product.price),
        stock: parseInt(product.stock, 10),
      };

      await axios.post(API_BASE_URL + '/products', formattedProduct);
      setSuccessMessage('Ürün başarıyla eklendi!');
      
      setProduct({
        name: '',
        brand: '',
        size: '',
        price: '',
        category: '',
        stock: ''
      });
      
      if (!brands.includes(formattedProduct.brand)) {
        setBrands(prevBrands => [...prevBrands, formattedProduct.brand]);
      }
      if (!categories.includes(formattedProduct.category)) {
        setCategories(prevCategories => [...prevCategories, formattedProduct.category]);
      }
      
      if (onProductAdded) {
        onProductAdded();
      }

    } catch (err) {
      console.error('Ürün eklenirken bir hata oluştu:', err);
      setErrorMessage('Ürün eklenirken bir hata oluştu.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <section className="add-product-container">
      <div className="editor-heading">
        <div>
          <span className="editor-eyebrow">Ürün kataloğu</span>
          <h3 className="add-product-title">Yeni ürün ekle</h3>
          <p>Ürün varyantını ve başlangıç stokunu kaydedin.</p>
        </div>
      </div>
      {successMessage && <div className="success-message">{successMessage}</div>}
      {errorMessage && <div className="error-message">{errorMessage}</div>}
      
      <form onSubmit={handleSubmit} className="add-product-form">
        <label className="field-group field-wide">
          <span>Ürün adı</span>
          <input className="form-input" type="text" name="name" value={product.name} onChange={handleChange} placeholder="Örn. Air Max" required />
        </label>
        <label className="field-group">
          <span>Marka</span>
          <input className="form-input" type="text" name="brand" list="brand-list" value={product.brand} onChange={handleChange} placeholder="Marka seçin veya yazın" required />
        </label>
        <datalist id="brand-list">
          {brands.map(brand => (
            <option key={brand} value={brand}>{capitalize(brand)}</option>
          ))}
        </datalist>
        <label className="field-group">
          <span>Kategori</span>
          <input className="form-input" type="text" name="category" list="category-list" value={product.category} onChange={handleChange} placeholder="Kategori seçin veya yazın" required />
        </label>
        <datalist id="category-list">
          {categories.map(category => (
            <option key={category} value={category}>{capitalize(category)}</option>
          ))}
        </datalist>
        <label className="field-group">
          <span>Beden</span>
          <input className="form-input" type="text" name="size" value={product.size} onChange={handleChange} placeholder="Örn. 42" required />
        </label>
        <label className="field-group">
          <span>Fiyat</span>
          <div className="input-with-suffix">
            <input className="form-input" type="number" name="price" step="0.01" value={product.price} onChange={handleChange} placeholder="0,00" required />
            <span>TL</span>
          </div>
        </label>
        <label className="field-group field-wide">
          <span>Başlangıç stoku</span>
          <input className="form-input" type="number" name="stock" value={product.stock} onChange={handleChange} placeholder="Adet" required />
        </label>
        <div className="form-actions field-wide">
          <button type="submit" className="form-button" disabled={loading}>
            {loading ? 'Ekleniyor...' : 'Ürün Oluştur'}
          </button>
        </div>
      </form>
    </section>
  );
};

export default AddProduct;