import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useApp } from '@/contexts/AppContext';
import { api } from '@/lib/api';
import { Quote } from '@/types';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Badge } from '@/components/ui/badge';
import { useToast } from '@/hooks/use-toast';
import { Loader2, AlertCircle, History } from 'lucide-react';
import { Alert, AlertDescription } from '@/components/ui/alert';

export default function QuoteHistory() {
  const { currentClientId } = useApp();
  const { toast } = useToast();
  const navigate = useNavigate();
  const [quotes, setQuotes] = useState<Quote[]>([]);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (currentClientId) {
      loadQuotes();
    }
  }, [currentClientId]);

  const loadQuotes = async () => {
    if (!currentClientId) return;
    
    setLoading(true);
    try {
      const data = await api.getQuotesByClient(currentClientId);
      setQuotes(data);
    } catch (error) {
      toast({
        title: 'Error',
        description: 'No se pudo cargar el historial de cotizaciones',
        variant: 'destructive',
      });
    } finally {
      setLoading(false);
    }
  };

  const getStatusColor = (status: string) => {
    const colors: Record<string, string> = {
      REQUESTED: 'bg-secondary',
      RISK_EVALUATED: 'bg-blue-500',
      PRICED: 'bg-yellow-500',
      COMPLETED: 'bg-green-500',
      REJECTED: 'bg-destructive',
    };
    return colors[status] || 'bg-secondary';
  };

  const getStatusText = (status: string) => {
    const texts: Record<string, string> = {
      REQUESTED: 'Solicitado',
      RISK_EVALUATED: 'Evaluado',
      PRICED: 'Calculado',
      COMPLETED: 'Completado',
      REJECTED: 'Rechazado',
    };
    return texts[status] || status;
  };

  const formatCurrency = (amount: number) => {
    return `S/ ${new Intl.NumberFormat('es-PE', {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    }).format(amount)}`;
  };

  if (!currentClientId) {
    return (
      <div className="max-w-7xl mx-auto">
        <Alert className="border-amber-200 bg-amber-50 text-amber-900">
          <AlertCircle className="h-4 w-4" />
          <AlertDescription>
            Por favor, cree primero un perfil de cliente para ver el historial de cotizaciones.
          </AlertDescription>
        </Alert>
      </div>
    );
  }

  return (
    <div className="max-w-7xl mx-auto">
      <Card className="border-border/50 shadow-[var(--shadow-card)]">
        <CardHeader>
          <div className="flex items-center gap-3">
            <div className="h-12 w-12 rounded-xl bg-gradient-to-br from-primary to-primary/80 flex items-center justify-center">
              <History className="h-6 w-6 text-primary-foreground" />
            </div>
            <div>
              <CardTitle className="text-2xl">Historial de Cotizaciones</CardTitle>
              <CardDescription className="text-base">Todas las solicitudes del cliente actual</CardDescription>
            </div>
          </div>
        </CardHeader>
        <CardContent>
          {loading ? (
            <div className="flex justify-center py-16">
              <Loader2 className="h-10 w-10 animate-spin text-primary" />
            </div>
          ) : quotes.length === 0 ? (
            <p className="text-center text-muted-foreground py-16 text-lg">No se encontraron cotizaciones</p>
          ) : (
            <div className="rounded-lg border border-border/50 overflow-hidden">
              <Table>
                <TableHeader>
                  <TableRow className="bg-muted/30">
                    <TableHead className="font-semibold">Fecha</TableHead>
                    <TableHead className="font-semibold">Propiedad</TableHead>
                    <TableHead className="text-right font-semibold">Monto</TableHead>
                    <TableHead className="font-semibold">Estado</TableHead>
                    <TableHead className="text-right font-semibold">Tasa</TableHead>
                    <TableHead className="text-right font-semibold">TCEA</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {quotes.map((quote) => (
                    <TableRow
                      key={quote.id}
                      className="cursor-pointer hover:bg-accent/30 transition-colors"
                      onClick={() => navigate(`/quotes/${quote.id}`)}
                    >
                      <TableCell className="font-medium">
                        {new Date(quote.createdAt).toLocaleDateString('es-PE')}
                      </TableCell>
                      <TableCell className="font-medium">
                        {quote.property?.alias || 'N/A'}
                      </TableCell>
                      <TableCell className="text-right font-medium">
                        {formatCurrency(quote.amount)}
                      </TableCell>
                      <TableCell>
                        <Badge className={`${getStatusColor(quote.status)} text-white`}>
                          {getStatusText(quote.status)}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-right font-medium">
                        {quote.interestRate ? `${quote.interestRate.toFixed(2)}%` : '-'}
                      </TableCell>
                      <TableCell className="text-right font-medium">
                        {quote.tcea ? `${quote.tcea.toFixed(2)}%` : '-'}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
