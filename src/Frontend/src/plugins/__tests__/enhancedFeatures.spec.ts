import { describe, it, expect, beforeEach, vi } from 'vitest';
import { setActivePinia, createPinia } from 'pinia';
import { useCartStore } from '@/stores/cartStore';
import { isJwtTokenValid, parseJwtPayload } from '@/stores/authStore';
import { GrpcWebClient, CategoryModel } from '@/services/grpcWebClient';
import type { CarPart } from '@/types';

const mockStorage: Record<string, string> = {};
vi.stubGlobal('localStorage', {
  getItem: (key: string) => mockStorage[key] ?? null,
  setItem: (key: string, value: string) => { mockStorage[key] = value; },
  removeItem: (key: string) => { delete mockStorage[key]; },
  clear: () => { Object.keys(mockStorage).forEach(k => delete mockStorage[k]); }
});

const part300: CarPart = {
  id: 99,
  name: 'Komplet tarcz 300 PLN',
  partNumber: 'TEST-300',
  categoryId: 1,
  manufacturer: 'Brembo',
  price: 300.00,
  stockQuantity: 10,
  description: 'Test',
  compatibility: 'VW Golf VII',
  imageUrl: '/images/parts/generic-part.svg',
  rating: 5.0
};

describe('Enhanced features unit tests', () => {
  beforeEach(() => {
    localStorage.clear();
    setActivePinia(createPinia());
  });

  it('grants free shipping at exactly 300.00 PLN threshold', () => {
    const cart = useCartStore();
    cart.addItem(part300, 1);

    expect(cart.totalPrice).toBeCloseTo(300.00);
    expect(cart.shippingCost).toBe(0);
    expect(cart.grandTotal).toBeCloseTo(300.00);
  });

  it('dynamically recalculates percentage coupon discount when cart quantity changes', () => {
    const cart = useCartStore();
    cart.addItem(part300, 1);
    cart.couponCode = 'TUNING20';
    cart.couponPercent = 20;
    cart.recalculateCoupon();
    expect(cart.discountAmount).toBeCloseTo(60.00);

    cart.updateQuantity(part300.id, 2); // 600 PLN -> 20% = 120 PLN
    expect(cart.discountAmount).toBeCloseTo(120.00);
  });

  it('validates JWT expiration and rejects unsigned mock tokens', () => {
    expect(isJwtTokenValid('mock.eyJzdWIiOiIxIn0.signature')).toBe(false);
    expect(isJwtTokenValid(null)).toBe(false);

    const header = btoa(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
    const validPayload = btoa(JSON.stringify({
      preferred_username: 'klient',
      exp: Math.floor(Date.now() / 1000) + 3600
    }));
    const expiredPayload = btoa(JSON.stringify({
      preferred_username: 'klient',
      exp: Math.floor(Date.now() / 1000) - 60
    }));

    expect(isJwtTokenValid(`${header}.${validPayload}.sig`)).toBe(true);
    expect(isJwtTokenValid(`${header}.${expiredPayload}.sig`)).toBe(false);
    expect(parseJwtPayload(`${header}.${validPayload}.sig`)?.preferred_username).toBe('klient');
  });

  it('correctly unpacks gRPC-Web binary data frame and 0x80 trailer frame', () => {
    const cat = new CategoryModel({ id: 7, name: 'Hamulce', slug: 'hamulce' });
    const msgBytes = cat.serialize();
    const trailerText = new TextEncoder().encode('grpc-status: 0\r\n');

    const combined = new Uint8Array(5 + msgBytes.length + 5 + trailerText.length);
    // Data frame (0x00)
    combined[0] = 0x00;
    combined[1] = (msgBytes.length >>> 24) & 0xff;
    combined[2] = (msgBytes.length >>> 16) & 0xff;
    combined[3] = (msgBytes.length >>> 8) & 0xff;
    combined[4] = msgBytes.length & 0xff;
    combined.set(msgBytes, 5);

    // Trailer frame (0x80)
    const tOffset = 5 + msgBytes.length;
    combined[tOffset] = 0x80;
    combined[tOffset + 1] = (trailerText.length >>> 24) & 0xff;
    combined[tOffset + 2] = (trailerText.length >>> 16) & 0xff;
    combined[tOffset + 3] = (trailerText.length >>> 8) & 0xff;
    combined[tOffset + 4] = trailerText.length & 0xff;
    combined.set(trailerText, tOffset + 5);

    const unpacked = GrpcWebClient.unpackGrpcWebFrames(combined);
    expect(unpacked.grpcStatus).toBe(0);
    const decoded = CategoryModel.deserialize(unpacked.messagePayload);
    expect(decoded.id).toBe(7);
    expect(decoded.name).toBe('Hamulce');
  });
});
