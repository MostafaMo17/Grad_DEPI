using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace MediCare.Data.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _dbContext;
        private IDbContextTransaction? _transaction;

        public UnitOfWork(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task BeginTransactionAsync()
        {
            _transaction = await _dbContext.Database.BeginTransactionAsync();
        }

        public async Task CommitAsync()
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async Task RollbackAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _dbContext.SaveChangesAsync();
        }
            
        // sp_getapplock with LockOwner 
        public async Task AcquireDoctorLockAsync(int doctorId)
        {
            SqlParameter resourceParameter = new SqlParameter("@resource", "MediCare.Doctor." + doctorId);
            SqlParameter resultParameter = new SqlParameter("@result", SqlDbType.Int);
            resultParameter.Direction = ParameterDirection.Output;

            await _dbContext.Database.ExecuteSqlRawAsync(
                "EXEC @result = sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000",
                resultParameter,
                resourceParameter);

            // 0 or 1 = lock granted, A negative number = timeout, cancelled or deadlock.
            int result = (int)resultParameter.Value;
            if (result < 0)
            {
                throw new ConflictException("The doctor's schedule is busy right now. Please try again.");
            }
        }
    }
}