import { test, expect } from '@playwright/test';

// Helper generating a structurally valid non-expired JWT for route-guard checks in mocked E2E tests
function createTestJwt(username: string, roles: string[]): string {
  const header = Buffer.from(JSON.stringify({ alg: 'HS256', typ: 'JWT' })).toString('base64url');
  const payload = Buffer.from(JSON.stringify({
    sub: '1',
    preferred_username: username,
    email: `${username}@autopartspro.pl`,
    roles,
    exp: Math.floor(Date.now() / 1000) + 3600
  })).toString('base64url');
  return `${header}.${payload}.testsignature`;
}

test.describe('AutoParts Pro E2E Tests', () => {
  test.beforeEach(async ({ page }) => {
    await page.route('**/hubs/**', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          negotiateVersion: 1,
          connectionId: 'mock-connection-id',
          availableTransports: []
        })
      });
    });

    await page.route('**/images/**', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'image/svg+xml',
        body: '<svg xmlns="http://www.w3.org/2000/svg" width="10" height="10"></svg>'
      });
    });

    await page.route('**/api/notifications*', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ unreadCount: 0, totalCount: 0, notifications: [] })
      });
    });

    await page.route('**/api/wishlist*', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([])
      });
    });

    await page.route('**/api/vehicle/sample-vins', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([{ vin: 'WVWZZZAUZJW123456', label: 'VW Golf VII (2018)' }])
      });
    });

    await page.route('**/api/vehicle/**', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([])
      });
    });

    await page.route('**/api/auth/login', async route => {
      const body = JSON.parse(route.request().postData() || '{}');
      const username = body.username || 'klient';
      const roles = username === 'admin' ? ['admin', 'customer'] : ['customer'];
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          token: createTestJwt(username, roles),
          user: {
            id: 1,
            username,
            email: `${username}@autopartspro.pl`,
            fullName: 'Jan Kowalski',
            phone: '+48 501 602 703',
            shippingAddress: 'ul. Motoryzacyjna 15/4, Warszawa',
            preferredCourier: 'InPost Paczkomaty 24/7',
            roles
          }
        })
      });
    });

    await page.route('**/api/auth/profile', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          id: 1,
          username: 'klient',
          email: 'klient@autopartspro.pl',
          fullName: 'Jan Kowalski',
          phone: '+48 501 602 703',
          shippingAddress: 'ul. Motoryzacyjna 15/4, Warszawa',
          preferredCourier: 'InPost Paczkomaty 24/7',
          roles: ['customer']
        })
      });
    });

    await page.route('**/api/catalog/parts/*/reviews*', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([])
      });
    });

    await page.route('**/api/catalog/categories', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([
          { id: 1, name: 'Układ Hamulcowy', slug: 'hamulce', icon: 'mdi-disc-alert', partsCount: 2 },
          { id: 2, name: 'Zawieszenie', slug: 'zawieszenie', icon: 'mdi-car-esp', partsCount: 1 }
        ])
      });
    });

    await page.route('**/api/catalog/parts*', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          totalCount: 2,
          parts: [
            {
              id: 1,
              name: 'Tarcze hamulcowe przednie wentylowane 312mm',
              partNumber: 'BRE-09.9772.11',
              categoryId: 1,
              categoryName: 'Układ Hamulcowy',
              manufacturer: 'Brembo',
              price: 349.99,
              stockQuantity: 10,
              description: 'Wysokowydajne tarcze hamulcowe.',
              compatibility: 'VW Golf VII, Audi A3 8V',
              imageUrl: '/images/parts/BRE-09.9772.11.jpg',
              rating: 4.9
            },
            {
              id: 2,
              name: 'Amortyzator przedni gazowy B4',
              partNumber: 'BIL-22-131607',
              categoryId: 2,
              categoryName: 'Zawieszenie',
              manufacturer: 'Bilstein',
              price: 389.00,
              stockQuantity: 5,
              description: 'Gazowy amortyzator jednorurowy.',
              compatibility: 'Audi A4 B8',
              imageUrl: '/images/parts/BIL-22-131607.jpg',
              rating: 4.8
            }
          ]
        })
      });
    });

    const ordersList = [
      {
        id: 101,
        customerName: 'Jan Kowalski',
        email: 'klient@autopartspro.pl',
        phone: '+48 500 100 200',
        shippingAddress: 'ul. Rajdowa 12, Warszawa',
        status: 'Paid',
        shippingCost: 0,
        totalPrice: 349.99,
        createdAt: '2026-10-21 14:00:00',
        paymentMethod: 'Card',
        returnStatus: 'None',
        items: [
          {
            id: 1,
            partId: 1,
            partName: 'Tarcze hamulcowe przednie wentylowane 312mm',
            partNumber: 'BRE-09.9772.11',
            quantity: 1,
            unitPrice: 349.99,
            totalPrice: 349.99
          }
        ]
      }
    ];

    await page.route('**/api/orders/return', async route => {
      const data = JSON.parse(route.request().postData() || '{}');
      const order = ordersList.find(o => o.id === data.orderId);
      if (order) {
        order.status = 'ReturnRequested';
        order.returnStatus = 'Pending';
        (order as any).returnReason = data.reason;
      }
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          success: true,
          message: 'Zgłoszenie zwrotu RMA oczekuje na weryfikację.',
          orderId: data.orderId,
          newStatus: 'ReturnRequested',
          returnStatus: 'Pending'
        })
      });
    });

    await page.route('**/api/orders*', async route => {
      if (route.request().method() === 'POST') {
        const payload = JSON.parse(route.request().postData() || '{}');
        const newOrder = {
          id: 102,
          customerName: payload.customerName,
          email: payload.email,
          phone: payload.phone,
          shippingAddress: payload.shippingAddress,
          status: payload.deferPayment ? 'PendingPayment' : 'Paid',
          shippingCost: 0,
          totalPrice: 349.99,
          createdAt: '2026-10-21 20:00:00',
          paymentMethod: payload.paymentMethod || 'Card',
          returnStatus: 'None',
          items: payload.items.map((i: any, idx: number) => ({
            id: idx + 1,
            partId: i.partId,
            partName: 'Tarcze hamulcowe przednie wentylowane 312mm',
            partNumber: 'BRE-09.9772.11',
            quantity: i.quantity,
            unitPrice: 349.99,
            totalPrice: 349.99 * i.quantity
          }))
        };
        ordersList.unshift(newOrder);
        await route.fulfill({
          status: 201,
          contentType: 'application/json',
          body: JSON.stringify(newOrder)
        });
      } else {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(ordersList)
        });
      }
    });

    await page.route('**/api/payment/process', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          success: true,
          transactionId: 'TX-20261205-TEST1234',
          trackingNumber: 'INP261205123456',
          message: 'Płatność powiodła się.'
        })
      });
    });
  });

  test('1. Powinien załadować stronę główną sklepu z katalogiem i kategoriami', async ({ page }) => {
    await page.goto('/portal/');
    await expect(page).toHaveTitle(/AutoParts Pro/);
    await expect(page.getByText('AUTOPARTSPRO').first()).toBeVisible();
    await expect(page.getByText('Układ Hamulcowy').first()).toBeVisible();
    await expect(page.getByText('Tarcze hamulcowe przednie wentylowane 312mm').first()).toBeVisible();
  });

  test('2. Powinien dodać część do koszyka i wyświetlić ją w koszyku', async ({ page }) => {
    await page.goto('/portal/');
    const addToCartBtn = page.getByRole('button', { name: 'Do koszyka' }).first();
    await addToCartBtn.click();

    await page.goto('/portal/cart');
    await expect(page.getByRole('heading', { name: 'Twój Koszyk Zakupowy' })).toBeVisible();
    await expect(page.getByText('Amortyzator przedni gazowy B4').first()).toBeVisible();
    await expect(page.getByRole('link', { name: 'Przejdź do kasy' })).toBeVisible();
  });

  test('3. Powinien przejść dwuetapowy proces kasy i płatności przez API', async ({ page }) => {
    await page.goto('/portal/');
    await page.getByRole('button', { name: 'Do koszyka' }).first().click();
    await page.goto('/portal/checkout');

    await expect(page.getByRole('heading', { name: 'Kasa i Dostawa' })).toBeVisible();
    await page.getByRole('button', { name: 'Kupuję i płacę' }).click();

    await expect(page.getByText('Bezpieczna Bramka Płatności')).toBeVisible();
    await page.getByRole('button', { name: /Potwierdź i zapłać/ }).click();

    await expect(page.getByRole('heading', { name: 'Zamówienie Zostało Złożone!' })).toBeVisible({ timeout: 10000 });
    await expect(page.getByText('TX-20261205-TEST1234', { exact: true })).toBeVisible();
  });

  test('4. Powinien zalogować klienta, wyświetlić historię zamówień i zgłosić zwrot RMA', async ({ page }) => {
    await page.goto('/portal/login');
    await page.getByRole('button', { name: /Klient \(klient/ }).click();
    await expect(page).toHaveURL(/\/portal\/$/);

    await page.goto('/portal/orders');
    await expect(page.getByRole('heading', { name: 'Historia Twoich Zamówień' })).toBeVisible();
    await expect(page.getByText('Zamówienie #101')).toBeVisible();

    await page.getByRole('button', { name: 'Zgłoś zwrot części' }).first().click();
    await expect(page.getByText('Zgłoś Zwrot dla Zamówienia #101')).toBeVisible();
    await page.getByRole('button', { name: 'Potwierdź zwrot' }).click();

    await expect(page.getByText('Zwrot w weryfikacji RMA').first()).toBeVisible({ timeout: 5000 });
  });
});
