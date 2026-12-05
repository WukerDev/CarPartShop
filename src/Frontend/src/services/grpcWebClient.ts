import {
  CatalogServiceClient,
  OrderServiceClient,
  PaymentServiceClient,
  NotificationServiceClient,
  GetCategoriesRequest,
  GetCategoriesResponse,
  GetPartsRequest,
  GetPartsResponse,
  GetPartByIdRequest,
  GetPartByIdResponse,
  CreateOrderRequest,
  OrderResponse,
  GetOrdersRequest,
  GetOrdersResponse,
  GetOrderByIdRequest,
  RequestReturnRequest,
  RequestReturnResponse,
  ProcessPaymentRequest,
  ProcessPaymentResponse,
  GetNotificationsRequest,
  GetNotificationsResponse,
  CategoryModel,
  CarPartModel,
  OrderItemModel,
  OrderItemInput
} from '@/clients/generated';

export {
  CatalogServiceClient,
  OrderServiceClient,
  PaymentServiceClient,
  NotificationServiceClient,
  GetCategoriesRequest,
  GetCategoriesResponse,
  GetPartsRequest,
  GetPartsResponse,
  GetPartByIdRequest,
  GetPartByIdResponse,
  CreateOrderRequest,
  OrderResponse,
  GetOrdersRequest,
  GetOrdersResponse,
  GetOrderByIdRequest,
  RequestReturnRequest,
  RequestReturnResponse,
  ProcessPaymentRequest,
  ProcessPaymentResponse,
  GetNotificationsRequest,
  GetNotificationsResponse,
  CategoryModel,
  CarPartModel,
  OrderItemModel,
  OrderItemInput
};

export interface GrpcBinaryDiagnostics {
  ok: boolean;
  service: string;
  method: string;
  latencyMs: number;
  requestBytes: number;
  responseBytes: number;
  itemsCount: number;
  grpcStatus: number;
  error?: string;
}

export class GrpcWebClient {
  private hostname: string;
  public readonly catalog: CatalogServiceClient;
  public readonly orders: OrderServiceClient;
  public readonly payments: PaymentServiceClient;
  public readonly notifications: NotificationServiceClient;

  constructor(hostname = '') {
    this.hostname = hostname;
    this.catalog = new CatalogServiceClient(hostname);
    this.orders = new OrderServiceClient(hostname);
    this.payments = new PaymentServiceClient(hostname);
    this.notifications = new NotificationServiceClient(hostname);
  }

  async getCategories(token?: string): Promise<GetCategoriesResponse> {
    const meta: Record<string, string> = {};
    if (token) meta['Authorization'] = `Bearer ${token}`;
    return this.catalog.GetCategories(new GetCategoriesRequest(), meta);
  }

  async getParts(params?: { categoryId?: number; search?: string; minPrice?: number; maxPrice?: number; inStockOnly?: boolean }, token?: string): Promise<GetPartsResponse> {
    const meta: Record<string, string> = {};
    if (token) meta['Authorization'] = `Bearer ${token}`;
    const req = new GetPartsRequest({
      category_id: params?.categoryId,
      search: params?.search,
      min_price: params?.minPrice,
      max_price: params?.maxPrice,
      in_stock_only: params?.inStockOnly
    });
    return this.catalog.GetParts(req, meta);
  }

  async getPartById(id: number, token?: string): Promise<GetPartByIdResponse> {
    const meta: Record<string, string> = {};
    if (token) meta['Authorization'] = `Bearer ${token}`;
    const req = new GetPartByIdRequest({ id });
    return this.catalog.GetPartById(req, meta);
  }

  async createOrder(payload: { customerName: string; email: string; phone: string; shippingAddress: string; paymentMethod: string; items: { partId: number; quantity: number }[] }, token?: string): Promise<OrderResponse> {
    const meta: Record<string, string> = {};
    if (token) meta['Authorization'] = `Bearer ${token}`;
    const req = new CreateOrderRequest({
      customer_name: payload.customerName,
      email: payload.email,
      phone: payload.phone,
      shipping_address: payload.shippingAddress,
      payment_method: payload.paymentMethod,
      items: payload.items.map(i => new OrderItemInput({ part_id: i.partId, quantity: i.quantity }))
    });
    return this.orders.CreateOrder(req, meta);
  }

  async getOrders(params?: { userId?: string; email?: string }, token?: string): Promise<GetOrdersResponse> {
    const meta: Record<string, string> = {};
    if (token) meta['Authorization'] = `Bearer ${token}`;
    const req = new GetOrdersRequest({
      user_id: params?.userId,
      email: params?.email
    });
    return this.orders.GetOrders(req, meta);
  }

  async getOrderById(id: number, token?: string): Promise<OrderResponse> {
    const meta: Record<string, string> = {};
    if (token) meta['Authorization'] = `Bearer ${token}`;
    const req = new GetOrderByIdRequest({ id });
    return this.orders.GetOrderById(req, meta);
  }

  async requestReturn(payload: { orderId: number; reason: string; comments?: string }, token?: string): Promise<RequestReturnResponse> {
    const meta: Record<string, string> = {};
    if (token) meta['Authorization'] = `Bearer ${token}`;
    const req = new RequestReturnRequest({
      order_id: payload.orderId,
      reason: payload.reason,
      comments: payload.comments
    });
    return this.orders.RequestReturn(req, meta);
  }

  async processPayment(payload: { orderId: number; amount: number; paymentMethod: string; cardNumber?: string; cardExpiry?: string; cardCvv?: string; blikCode?: string }, token?: string): Promise<ProcessPaymentResponse> {
    const meta: Record<string, string> = {};
    if (token) meta['Authorization'] = `Bearer ${token}`;
    const req = new ProcessPaymentRequest({
      order_id: payload.orderId,
      amount: payload.amount,
      payment_method: payload.paymentMethod,
      card_number: payload.cardNumber,
      card_expiry: payload.cardExpiry,
      card_cvv: payload.cardCvv,
      blik_code: payload.blikCode
    });
    return this.payments.ProcessPayment(req, meta);
  }

  /**
   * Browser-native gRPC-Web binary call with full length-prefixed framing & trailer (0x80) inspection.
   */
  async invokeRpc<TReq, TRes>(
    service: string,
    method: string,
    requestPayload: TReq,
    serializer: (req: TReq) => Uint8Array,
    deserializer: (bytes: Uint8Array) => TRes,
    token?: string
  ): Promise<TRes> {
    const url = `${this.hostname}/${service}/${method}`;
    const rawBytes = serializer(requestPayload);
    const framed = new Uint8Array(5 + rawBytes.length);
    framed[0] = 0x00;
    const len = rawBytes.length;
    framed[1] = (len >>> 24) & 0xff;
    framed[2] = (len >>> 16) & 0xff;
    framed[3] = (len >>> 8) & 0xff;
    framed[4] = len & 0xff;
    framed.set(rawBytes, 5);

    const headers: Record<string, string> = {
      'Content-Type': 'application/grpc-web+proto',
      'Accept': 'application/grpc-web+proto',
      'X-Grpc-Web': '1',
      'X-User-Agent': 'grpc-web-javascript/0.1'
    };

    if (token) {
      headers['Authorization'] = `Bearer ${token}`;
    }

    const response = await fetch(url, {
      method: 'POST',
      headers,
      body: framed
    });

    if (!response.ok) {
      throw new Error(`gRPC-Web HTTP ${response.status}: ${response.statusText}`);
    }

    const headerStatus = response.headers.get('grpc-status');
    if (headerStatus && headerStatus !== '0') {
      const msg = decodeURIComponent(response.headers.get('grpc-message') || 'gRPC error');
      throw new Error(`gRPC error (${headerStatus}): ${msg}`);
    }

    const buffer = await response.arrayBuffer();
    const bytes = new Uint8Array(buffer);

    const { messagePayload, grpcStatus, grpcMessage } = GrpcWebClient.unpackGrpcWebFrames(bytes);
    if (grpcStatus !== 0) {
      throw new Error(`gRPC error (${grpcStatus}): ${grpcMessage || 'RPC failed'}`);
    }

    return deserializer(messagePayload);
  }

  static unpackGrpcWebFrames(bytes: Uint8Array): { messagePayload: Uint8Array; grpcStatus: number; grpcMessage: string } {
    let offset = 0;
    let messagePayload = new Uint8Array(0);
    let grpcStatus = 0;
    let grpcMessage = '';

    while (offset + 5 <= bytes.length) {
      const flag = bytes[offset];
      const frameLen =
        ((bytes[offset + 1] << 24) |
          (bytes[offset + 2] << 16) |
          (bytes[offset + 3] << 8) |
          bytes[offset + 4]) >>> 0;

      offset += 5;
      const end = Math.min(offset + frameLen, bytes.length);
      const frameData = bytes.slice(offset, end);
      offset = end;

      if ((flag & 0x80) === 0x80) {
        // Trailer frame (ASCII key: value\r\n)
        const trailerText = new TextDecoder().decode(frameData);
        for (const line of trailerText.split(/\r?\n/)) {
          const idx = line.indexOf(':');
          if (idx > 0) {
            const key = line.slice(0, idx).trim().toLowerCase();
            const val = line.slice(idx + 1).trim();
            if (key === 'grpc-status') grpcStatus = Number(val) || 0;
            if (key === 'grpc-message') grpcMessage = decodeURIComponent(val);
          }
        }
      } else {
        messagePayload = frameData;
      }
    }

    return { messagePayload, grpcStatus, grpcMessage };
  }

  /**
   * Executes a live binary Protobuf gRPC-Web call against CatalogService.GetParts and returns telemetry.
   */
  async pingCatalogProtobuf(token?: string): Promise<GrpcBinaryDiagnostics> {
    const service = 'carpartshop.catalog.CatalogService';
    const method = 'GetParts';
    const req = new GetPartsRequest({ in_stock_only: true });
    const reqBytes = req.serialize();
    const start = performance.now();

    try {
      let responseBytesLength = 0;
      const res = await this.invokeRpc(
        service,
        method,
        req,
        r => r.serialize(),
        b => {
          responseBytesLength = b.byteLength;
          return GetPartsResponse.deserialize(b);
        },
        token
      );
      const latencyMs = Math.round((performance.now() - start) * 10) / 10;
      return {
        ok: true,
        service,
        method,
        latencyMs,
        requestBytes: reqBytes.byteLength + 5,
        responseBytes: responseBytesLength,
        itemsCount: res.parts.length,
        grpcStatus: 0
      };
    } catch (err: any) {
      const latencyMs = Math.round((performance.now() - start) * 10) / 10;
      return {
        ok: false,
        service,
        method,
        latencyMs,
        requestBytes: reqBytes.byteLength + 5,
        responseBytes: 0,
        itemsCount: 0,
        grpcStatus: 2,
        error: err.message || 'gRPC-Web error'
      };
    }
  }
}

export const grpcWebClient = new GrpcWebClient();
export const catalogGrpcClient = grpcWebClient.catalog;
export const orderGrpcClient = grpcWebClient.orders;
export const paymentGrpcClient = grpcWebClient.payments;
export const notificationGrpcClient = grpcWebClient.notifications;
