using RentaCar.Models;
using Neo4j.Driver;

namespace RentaCar.Services
{
    public class ReservationService
    {
        private readonly IDriver _driver;

        public ReservationService(IDriver driver)
        {
            _driver = driver;
        }

        public async Task<IResultCursor> AddReservation(Reservation reservation)
        {
            var session = _driver.AsyncSession();
            var parameters = new
            {
                Id = Guid.NewGuid().ToString(),
                pickupDate = reservation.PickupDate.ToString("yyyy-MM-ddTHH:mm:ss"),
                returnDate = reservation.ReturnDate.ToString("yyyy-MM-ddTHH:mm:ss")
            };

            var query = @"
                        CREATE (r:Reservation {
                            Id: $Id,
                            pickupDate: $pickupDate,
                            returnDate: $returnDate
                        })";

            var result = await session.RunAsync(query, parameters);
            return result;
        }

        public async Task<List<Reservation>> AllReservations()
        {
            var session = _driver.AsyncSession();
            var result = await session.ReadTransactionAsync(async tx =>
            {
                var query = "MATCH (n:Reservation) RETURN n";
                var cursor = await tx.RunAsync(query);
                var reservations = new List<Reservation>();

                await cursor.ForEachAsync(record =>
                {
                    var node = record["n"].As<INode>();
                    var reservation = MapNodeToReservation(node);
                    reservations.Add(reservation);
                            
                });

                    return reservations;
            });

            return result;
                
        }

        public async Task<IResultCursor> RemoveReservation(string reservationId)
        {
            var session = _driver.AsyncSession();
            var parameters = new { reservationId };

            return await session.WriteTransactionAsync(async tx =>
            {
                var checkReservationQuery = @"
                    MATCH (r:Reservation)
                    WHERE r.Id = $reservationId
                    RETURN COUNT(r) as count";

                var checkResult = await tx.RunAsync(checkReservationQuery, parameters);
                var count = await checkResult.SingleAsync(r => r["count"].As<int>());

                if (count == 0)
                {
                    return null;
                }

                var deleteQuery = @"
                    MATCH (reservation:Reservation {Id: $reservationId})
                    OPTIONAL MATCH (vehicle:Vehicle)-[reserved:RESERVED]->(reservation)
                    OPTIONAL MATCH (user:User)-[makes:MAKES]->(reservation)
                    WITH reservation, vehicle, reserved, collect(makes) as makesRelations
                    DELETE reserved
                    FOREACH (rel IN makesRelations | DELETE rel)
                    WITH vehicle, reservation
                    DELETE reservation
                    WITH vehicle
                    WHERE vehicle IS NOT NULL
                    OPTIONAL MATCH (vehicle)-[:RESERVED]->(remaining:Reservation)
                    WITH vehicle, COUNT(remaining) as remainingReservations
                    SET vehicle.availability = remainingReservations = 0
                    RETURN vehicle";

                return await tx.RunAsync(deleteQuery, parameters);
            });
        }

        public async Task<IResultCursor> UpdateReservation(string reservationId, DateTime newPickupDate, DateTime newReturnDate)
        {
            var session = _driver.AsyncSession();
                
            var checkReservationQuery = "MATCH (r:Reservation) WHERE r.Id = $aId RETURN COUNT(r) as count";
            var checkReservationParameters = new { aId = reservationId };
            var result = await session.RunAsync(checkReservationQuery, checkReservationParameters);

            var count = await result.SingleAsync(r => r["count"].As<int>());

            if (count == 0)
            {
                return null;
            }

            var Updateparameters = new
            {
                aId = reservationId,
                pickupDate = newPickupDate.ToString("yyyy-MM-ddTHH:mm:ss"),
                returnDate = newReturnDate.ToString("yyyy-MM-ddTHH:mm:ss")
            };

            var Updatequery = @"MATCH (n:Reservation) WHERE n.Id=$aId
                        SET n.pickupDate=$pickupDate
                        SET n.returnDate=$returnDate
                        RETURN n";
            
            var updateResult = await session.RunAsync(Updatequery, Updateparameters);
            return updateResult;
                
        }

        public async Task<List<Reservation>> GetReservationsForUser(string userId)
        {
            var session = _driver.AsyncSession();
                
            var result = await session.ReadTransactionAsync(async tx =>
            {
                var query = @"
                    MATCH (u:User {Id: $userId})-[:MAKES]->(r:Reservation)
                    RETURN r";

                var parameters = new { userId };

                var cursor = await tx.RunAsync(query, parameters);
                var reservations = new List<Reservation>();

                await cursor.ForEachAsync(record =>
                {
                    var node = record["r"].As<INode>();
                    var reservation = MapNodeToReservation(node);
                    reservations.Add(reservation);
                });

                return reservations;
            });

            return result;
                
        }

        private Reservation MapNodeToReservation(INode node)
        {
            var reservation = new Reservation
            {
                Id = node.Properties["Id"].As<string>(),
                PickupDate = DateTime.Parse(node.Properties["pickupDate"].As<string>()),
                ReturnDate = DateTime.Parse(node.Properties["returnDate"].As<string>()),   
                    
            };

            return reservation;
        }

    }
}
