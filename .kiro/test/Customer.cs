// SPDX-License-Identifier: Proprietary
namespace Perpaxis.Forge.Reference.Domains.Customers
{
    using System;
    using System.Collections.Generic;
    using Perpaxis.Forge.Core.Entities;
    using Perpaxis.Forge.Core.Persistence;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    /// <summary>
    /// Represents a customer in the system.
    /// </summary>
    public sealed class Customer : TenantEntity<Guid>
    {
        /// <summary>
        /// Gets or sets the customer name.
        /// </summary>
        public required string Name { get; set; }

        /// <summary>
        /// Gets or sets the customer email.
        /// </summary>
        public required string Email { get; set; }

        /// <summary>
        /// Gets or sets the customer phone number.
        /// </summary>
        public string Phone { get; set; }
    }

    /// <summary>
    /// Configuration for the Customer entity.
    /// </summary>
    public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.HasIndex("TenantId", nameof(Customer.Email)).IsUnique();
            builder.HasIndex("TenantId", nameof(Customer.Name));
            
            builder.Property(c => c.Name).IsRequired().HasMaxLength(200);
            builder.Property(c => c.Email).IsRequired().HasMaxLength(256);
            builder.Property(c => c.Phone).HasMaxLength(20);
        }
    }

    /// <summary>
    /// Service for customer operations.
    /// </summary>
    public sealed class CustomerService
    {
        private readonly IRepository<Customer, Guid> _repository;
        private readonly IUnitOfWork _unitOfWork;

        public CustomerService(IRepository<Customer, Guid> repository, IUnitOfWork unitOfWork)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        public async System.Threading.Tasks.Task<Customer> GetAsync(Guid id)
        {
            return await _repository.GetByIdAsync(id);
        }
    }

    /// <summary>
    /// Module for customer domain.
    /// </summary>
    public sealed class CustomerModule : IDomainModule
    {
        public void RegisterServices(IServiceCollection services)
        {
            services.AddScoped<CustomerService>();
        }
    }

    /// <summary>
    /// Customer DTO for API responses.
    /// </summary>
    public record CustomerDto
    {
        public required Guid Id { get; init; }
        public required string Name { get; init; }
        public required string Email { get; init; }
        public string Phone { get; init; }
    }
}
