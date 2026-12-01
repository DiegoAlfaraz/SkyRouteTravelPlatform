# Reservas de demo

`POST /api/bookings` recibe `offerId`, `query` con los criterios de `GET /api/flights` (incluido `passengers` como entero) y `holder` con `fullName`, `email` y `documentNumber`. La API resuelve la oferta y calcula sus importes a partir de la búsqueda enviada.

Las reglas pertenecen al ejercicio. Después de recortar espacios externos, el **National ID** de una ruta entre aeropuertos del mismo país admite de 7 a 9 dígitos ASCII. El **Passport Number** de una ruta entre países distintos admite de 6 a 12 letras o dígitos ASCII.

La API devuelve `400` con errores por campo, `404` si la oferta no corresponde a la búsqueda y `201` con `reference`, `currency`, `pricePerPassenger`, `passengers` y `totalPrice` al confirmar. La referencia, la oferta y el desglose se guardan en memoria hasta que se reinicia la API.
