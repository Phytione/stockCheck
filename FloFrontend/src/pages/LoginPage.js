import React, { useState } from 'react';
import axios from 'axios';
import { API_BASE_URL } from '../config/api';

const LoginPage = ({ onLogin }) => {
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');

  const handleSubmit = async (event) => {
    event.preventDefault();
    setError('');
    try {
      await axios.post(`${API_BASE_URL}/auth/login`, { username, password, rememberMe: true });
      onLogin();
    } catch {
      setError('Kullanıcı adı veya parola hatalı.');
    }
  };

  return (
    <div className="login-page">
      <form onSubmit={handleSubmit} className="login-form">
        <h1>Stok Takip Girişi</h1>
        {error && <div className="error-message">{error}</div>}
        <label>
          Kullanıcı adı
          <input value={username} onChange={(event) => setUsername(event.target.value)} required />
        </label>
        <label>
          Parola
          <input type="password" value={password} onChange={(event) => setPassword(event.target.value)} required />
        </label>
        <button type="submit">Giriş Yap</button>
      </form>
    </div>
  );
};

export default LoginPage;
