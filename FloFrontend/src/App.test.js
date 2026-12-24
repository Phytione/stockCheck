import { render, screen } from '@testing-library/react';
import App from './App';

jest.mock('axios', () => ({
  __esModule: true,
  default: {
    defaults: {},
    get: () => Promise.resolve({ data: [] }),
    post: () => Promise.resolve({ data: {} }),
    delete: () => Promise.resolve({ data: {} }),
  },
}));

test('renders the stock management application', async () => {
  render(<App />);
  expect(await screen.findByRole('heading', { name: 'Ürün Yönetimi' })).toBeInTheDocument();
});
