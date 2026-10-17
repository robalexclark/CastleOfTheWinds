// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:1a62; signature and types are provisional.
// Calls: [FUN_1058_1f58, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1080_175e]
// Callers: [FUN_1008_3168]

undefined2 __cdecl16far FUN_1068_1a62(void)

{
  int iVar1;
  undefined2 uVar2;
  uint *puVar3;
  int iVar4;
  
  DAT_10f8_4dea = FUN_1058_1f58(0x73,0x42);
  uVar2 = 0;
  if (DAT_10f8_4dea != 0) {
    iVar1 = LOCALLOCK(0x1058,DAT_10f8_4dea);
    *(byte *)(iVar1 + 9) = *(byte *)(iVar1 + 9) | 0x40;
    *(byte *)(iVar1 + 9) = *(byte *)(iVar1 + 9) | 0x80;
    *(undefined2 *)(iVar1 + 0x26) = 0xf;
    *(undefined2 *)(iVar1 + 0x24) = 0xf;
    *(undefined2 *)(iVar1 + 0x18) = 0x4240;
    *(undefined2 *)(iVar1 + 0x1a) = 0xf;
    puVar3 = (uint *)(iVar1 + 0x28);
    iVar4 = 0;
    do {
      *puVar3 = *puVar3 ^ (byte)(*(byte *)(iVar4 + 0x56) ^ (byte)*puVar3) & 0x7f;
      puVar3 = (uint *)((int)puVar3 + 5);
      iVar4 = iVar4 + 1;
    } while (iVar4 < 0xf);
    *(byte *)(iVar1 + 0x69) = *(byte *)(iVar1 + 0x69) | 0x80;
    *(undefined1 *)(iVar1 + 0x70) = 0xd;
    LOCALUNLOCK(0x1068,DAT_10f8_4dea);
    FUN_1080_175e();
    uVar2 = 1;
  }
  return uVar2;
}


