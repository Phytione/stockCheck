import React from 'react';
import { Outlet, NavLink, useLocation } from 'react-router-dom';
import { FaBoxes, FaShoppingCart, FaChartBar, FaTag } from 'react-icons/fa';
import axios from 'axios';
import { API_BASE_URL } from './config/api';

const Layout = ({ roles = [] }) => {
  const location = useLocation();

  const handleLogout = async () => {
    await axios.post(`${API_BASE_URL}/auth/logout`);
    window.location.reload();
  };

  return (
    <div className="layout">
      {/* Masaüstü ve Mobil Menü Paneli */}
      <div className="sidebar">
        <div className="sidebar-header">
          Stok Takip
        </div>
        <nav>
          <ul>
            <li>
              <NavLink to="/products" className={location.pathname === "/products" ? "active" : ""}>
                <FaBoxes />
                <span>Ürünler</span>
              </NavLink>
            </li>
            <li>
              <NavLink to="/sales" className={location.pathname === "/sales" ? "active" : ""}>
                <FaShoppingCart />
                <span>Satışlar</span>
              </NavLink>
            </li>
            <li>
              <NavLink to="/stocks" className={location.pathname === "/stocks" ? "active" : ""}>
                <FaChartBar />
                <span>Stoklar</span>
              </NavLink>
            </li>
            <li>
              <NavLink to="/topsales" className={location.pathname === "/topsales" ? "active" : ""}>
                <FaTag />
                <span>En Çok Satanlar</span>
              </NavLink>
            </li>
          </ul>
        </nav>
        <div className="sidebar-footer">
          <span>{roles.join(', ')}</span>
          <button type="button" onClick={handleLogout}>Çıkış Yap</button>
        </div>
      </div>

      {/* Ana içerik alanı */}
      <div className="content">
        <Outlet />
      </div>
    </div>
  );
};

export default Layout;