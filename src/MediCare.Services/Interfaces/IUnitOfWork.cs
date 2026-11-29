using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Services.Interfaces
{
    // Groups several database changes into one transaction: either all are saved or none
    public interface IUnitOfWork
    {
        Task BeginTransactionAsync();
        Task CommitAsync();
        Task RollbackAsync();

        // double booking prevention
        Task AcquireDoctorLockAsync(int doctorId);

    }
}
