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
using System.Text.RegularExpressions;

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

        // Letters, digits, colon and hyphen only, 3 to 32 characters. Covers "ESP32-001" and "AA:BB:CC:DD:EE:FF"
        // and keeps path characters like "/" and ".." out of the MAC.
        private static readonly Regex MacPattern = new("^[A-Za-z0-9:-]{3,32}$", RegexOptions.Compiled);

        public SensorResponseDto Register(SensorRegistrationDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.DeviceMac) || !MacPattern.IsMatch(dto.DeviceMac))
                throw new ArgumentException("Device MAC must be 3 to 32 characters: letters, digits, colons or hyphens only.");

            if (string.IsNullOrWhiteSpace(dto.ZoneId))
                throw new ArgumentException("Zone ID is required.");

            // A zone cannot be its own parent, that would be a one-step loop in the chain.
            if (string.Equals(dto.ZoneId, dto.ParentZoneId, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("A zone cannot be its own parent.");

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