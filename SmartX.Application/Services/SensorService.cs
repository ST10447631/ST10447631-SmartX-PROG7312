using Microsoft.AspNetCore.Http;
using SmartX.Application.DTOs;
using SmartX.Application.Exceptions;
using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SmartX.Application.Services
{
    public interface ISensorService
    {
        SensorResponseDto Register(SensorRegistrationDto dto);
        IReadOnlyList<SensorResponseDto> GetAll();
        Task<SensorResponseDto> AttachFileAsync(string deviceMac, IFormFile file, CancellationToken ct = default);
    }

    public class SensorService(
        ISensorRepository repository,
        IZoneValidationService zoneValidator,
        IFileStorageService fileStorage) : ISensorService
    {
        public SensorResponseDto Register(SensorRegistrationDto dto)
        {
            SensorNode? parent = dto.ParentZoneId is not null
                ? repository.GetZone(dto.ParentZoneId)
                : null;

            
            if (dto.ParentZoneId is not null && parent is null)
                throw new InvalidZoneChainException(dto.ParentZoneId);

            var node = new SensorNode
            {
                DeviceMac = dto.DeviceMac,
                ZoneId = dto.ZoneId,
                Category = dto.Category,
                ParentZone = parent
            };

            repository.Register(node);

            bool chainValid = dto.ParentZoneId is null || zoneValidator.IsZoneChainValid(dto.ParentZoneId);

            return new SensorResponseDto(
                node.DeviceMac, node.ZoneId, node.Category, chainValid, node.AttachedFileNames);
        }

        public IReadOnlyList<SensorResponseDto> GetAll() =>
            repository.GetAll()
                .Select(n => new SensorResponseDto(
                    n.DeviceMac, n.ZoneId, n.Category,
                    n.ParentZone is null || zoneValidator.IsZoneChainValid(n.ParentZone.ZoneId), n.AttachedFileNames))
                .ToList();
        public async Task<SensorResponseDto> AttachFileAsync(string deviceMac, IFormFile file, CancellationToken ct = default)
        {
            SensorNode? node = repository.GetByMac(deviceMac)
                ?? throw new KeyNotFoundException($"No sensor registered with MAC '{deviceMac}'.");

            string savedFileName = await fileStorage.SaveAsync(deviceMac, file, ct);
            node.AttachedFileNames.Add(savedFileName);

            bool chainValid = zoneValidator.IsZoneChainValid(node.ZoneId);

            return new SensorResponseDto(
                node.DeviceMac, node.ZoneId, node.Category, chainValid, node.AttachedFileNames);
        }

    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//