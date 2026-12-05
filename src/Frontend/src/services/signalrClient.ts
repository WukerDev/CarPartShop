import * as signalR from '@microsoft/signalr';

type OrderStatusCallback = (orderId: number, status: string, message: string) => void;
type StockUpdateCallback = (partId: number, newStock: number) => void;
type ReturnUpdateCallback = (orderId: number, returnStatus: string, message: string) => void;
type OrderPlacedCallback = (orderId: number, customerName: string, total: number) => void;
type NotificationCallback = (notification: any, unreadCount: number) => void;
type NotificationReadCallback = (id: number, unreadCount: number) => void;
type AllNotificationsReadCallback = () => void;

class SignalRService {
  private connection: signalR.HubConnection | null = null;
  private orderStatusListeners: OrderStatusCallback[] = [];
  private stockUpdateListeners: StockUpdateCallback[] = [];
  private returnUpdateListeners: ReturnUpdateCallback[] = [];
  private orderPlacedListeners: OrderPlacedCallback[] = [];
  private notificationListeners: NotificationCallback[] = [];
  private notificationReadListeners: NotificationReadCallback[] = [];
  private allNotificationsReadListeners: AllNotificationsReadCallback[] = [];

  public async startConnection(token?: string | null): Promise<boolean> {
    if (this.connection && this.connection.state === signalR.HubConnectionState.Connected) {
      return true;
    }

    if (this.connection) {
      try {
        await this.connection.stop();
      } catch {
        // Ignore stop errors
      }
      this.connection = null;
    }

    const hubUrl = '/hubs/shop';
    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl, {
        accessTokenFactory: () => token || localStorage.getItem('carpart_token') || '',
        skipNegotiation: false,
        transport: signalR.HttpTransportType.WebSockets | signalR.HttpTransportType.LongPolling
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000])
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    this.connection.on('ReceiveOrderStatusChanged', (orderId: number, status: string, message: string) => {
      this.orderStatusListeners.forEach(cb => cb(orderId, status, message));
    });

    this.connection.on('ReceiveStockUpdate', (partId: number, newStock: number) => {
      this.stockUpdateListeners.forEach(cb => cb(partId, newStock));
    });

    this.connection.on('ReceiveReturnUpdate', (orderId: number, returnStatus: string, message: string) => {
      this.returnUpdateListeners.forEach(cb => cb(orderId, returnStatus, message));
    });

    this.connection.on('ReceiveOrderPlaced', (orderId: number, customerName: string, total: number) => {
      this.orderPlacedListeners.forEach(cb => cb(orderId, customerName, total));
    });

    this.connection.on('ReceiveNotification', (notification: any, unreadCount: number) => {
      this.notificationListeners.forEach(cb => cb(notification, unreadCount));
    });

    this.connection.on('ReceiveNotificationRead', (id: number, unreadCount: number) => {
      this.notificationReadListeners.forEach(cb => cb(id, unreadCount));
    });

    this.connection.on('ReceiveAllNotificationsRead', () => {
      this.allNotificationsReadListeners.forEach(cb => cb());
    });

    try {
      await this.connection.start();
      return true;
    } catch (err) {
      console.warn('[SignalR] Hub niedostępny (tryb offline/mock):', err);
      return false;
    }
  }

  public async joinUserChannel(userId: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected && userId) {
      try {
        await this.connection.invoke('JoinOrderUpdates', userId);
      } catch {
        // Ignore
      }
    }
  }

  public onOrderStatusChanged(cb: OrderStatusCallback): () => void {
    this.orderStatusListeners.push(cb);
    return () => {
      this.orderStatusListeners = this.orderStatusListeners.filter(l => l !== cb);
    };
  }

  public onStockUpdate(cb: StockUpdateCallback): () => void {
    this.stockUpdateListeners.push(cb);
    return () => {
      this.stockUpdateListeners = this.stockUpdateListeners.filter(l => l !== cb);
    };
  }

  public onReturnUpdate(cb: ReturnUpdateCallback): () => void {
    this.returnUpdateListeners.push(cb);
    return () => {
      this.returnUpdateListeners = this.returnUpdateListeners.filter(l => l !== cb);
    };
  }

  public onOrderPlaced(cb: OrderPlacedCallback): () => void {
    this.orderPlacedListeners.push(cb);
    return () => {
      this.orderPlacedListeners = this.orderPlacedListeners.filter(l => l !== cb);
    };
  }

  public onNotification(cb: NotificationCallback): () => void {
    this.notificationListeners.push(cb);
    return () => {
      this.notificationListeners = this.notificationListeners.filter(l => l !== cb);
    };
  }

  public onNotificationRead(cb: NotificationReadCallback): () => void {
    this.notificationReadListeners.push(cb);
    return () => {
      this.notificationReadListeners = this.notificationReadListeners.filter(l => l !== cb);
    };
  }

  public onAllNotificationsRead(cb: AllNotificationsReadCallback): () => void {
    this.allNotificationsReadListeners.push(cb);
    return () => {
      this.allNotificationsReadListeners = this.allNotificationsReadListeners.filter(l => l !== cb);
    };
  }

  public async stopConnection(): Promise<void> {
    if (this.connection) {
      await this.connection.stop();
      this.connection = null;
    }
  }
}

export const signalRService = new SignalRService();
