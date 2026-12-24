import React, { useEffect, useState } from "react";
import { BrowserRouter, Routes, Route } from "react-router-dom";
import axios from "axios";
import Layout from "./Layout";
import ProductsPage from "./pages/ProductsPage";
import SalesPage from "./pages/SalesPage";
import StocksPage from "./pages/StocksPage";
import NotFoundPage from "./pages/NotFoundPage";
import TopSalesPage from "./pages/TopSalesPage";
import LoginPage from "./pages/LoginPage";
import { API_BASE_URL } from "./config/api";

axios.defaults.withCredentials = true;

function App() {
  const [authChecked, setAuthChecked] = useState(false);
  const [authenticated, setAuthenticated] = useState(false);
  const [roles, setRoles] = useState([]);

  const checkAuthentication = async () => {
    try {
      const response = await axios.get(`${API_BASE_URL}/auth/me`);
      setRoles(response.data.roles || []);
      setAuthenticated(true);
    } catch {
      setAuthenticated(false);
      setRoles([]);
    } finally {
      setAuthChecked(true);
    }
  };

  useEffect(() => {
    checkAuthentication();
  }, []);

  if (!authChecked) return <div className="loading">Yükleniyor...</div>;
  if (!authenticated) return <LoginPage onLogin={() => setAuthenticated(true)} />;

  return (
    <BrowserRouter future={{ v7_startTransition: true, v7_relativeSplatPath: true }}>
      <Routes>
        <Route path="/" element={<Layout roles={roles} />}>
          <Route index element={<ProductsPage />} />
          <Route path="products" element={<ProductsPage />} />
          <Route path="sales" element={<SalesPage />} />
          <Route path="stocks" element={<StocksPage />} />
          <Route path="topsales" element={<TopSalesPage />} /> {/* 👈 Yeni sayfa yolu */}
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </BrowserRouter>
  );
}

export default App;